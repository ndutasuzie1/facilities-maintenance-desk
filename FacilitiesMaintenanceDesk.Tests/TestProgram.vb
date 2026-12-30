Imports System.IO
Imports MySql.Data.MySqlClient

''' <summary>
''' Tests the services against a real MySQL server.
''' Set FACILITIES_TEST_CONNECTION to an administrator connection string first (see README.md).
''' The exit code is 0 when every test passes.
''' </summary>
Public Module TestProgram

    Private Const Password As String = "Passw0rd-test"

    Private ReadOnly Authentication As New AuthenticationService()
    Private ReadOnly Requests As New RequestService()
    Private ReadOnly Technicians As New TechnicianService()
    Private ReadOnly Reports As New ReportService()

    Private _passed As Integer
    Private _failed As Integer
    Private _db As TestDatabase

    Public Function Main() As Integer
        Dim connection = Environment.GetEnvironmentVariable("FACILITIES_TEST_CONNECTION")
        If String.IsNullOrEmpty(connection) Then
            Console.Error.WriteLine("Set FACILITIES_TEST_CONNECTION, for example: Server=localhost;Port=3306;Uid=root;Pwd=...")
            Return 2
        End If

        Using database As New TestDatabase(connection)
            _db = database
            DatabaseConnection.Configure(database.AppConnection)
            TestDatabaseSetup()
            TestAuthentication()
            TestRequests()
            TestAssignmentsAndStatus()
            TestTechnicians()
            TestUserManagement()
            TestReports()
            TestPermissions()
            TestConfiguration()
        End Using

        Console.WriteLine()
        Console.WriteLine($"{_passed} passed, {_failed} failed")
        Return If(_failed = 0, 0, 1)
    End Function

    ' ---- Tests ----

    Private Sub TestDatabaseSetup()
        Section("Database")
        Run("All tables exist and are visible to the limited account", Sub() DatabaseConnection.EnsureSchemaExists())
        Run("Running the script twice does not duplicate technicians", Sub() AreEqual(5, Count("technicians")))
        Run("The script creates no user accounts", Sub() AreEqual(0, Count("users")))
        Run("A plain-text password is refused by the database",
            Sub() Throws(Of MySqlException)(Sub() _db.Scalar(
                "INSERT INTO users (full_name, username, password_hash, role) VALUES ('X', 'x', 'plain', 'OFFICER')")))
    End Sub

    Private Sub TestAuthentication()
        Section("Authentication")
        Run("The first officer can be created once only",
            Sub()
                IsTrue(Authentication.IsFirstOfficerNeeded())
                Authentication.CreateFirstOfficer("Olivia Officer", "officer", "", Password, Password)
                IsTrue(Not Authentication.IsFirstOfficerNeeded())
                Throws(Of AccessDeniedException)(Sub() Authentication.CreateFirstOfficer("Second", "second", "", Password, Password))
            End Sub)
        SignIn("officer")
        Authentication.CreateUser("Rita Requester", "rita", "rita@example.com", UserRole.Requester, Password, Password)
        Authentication.CreateUser("Sam Staff", "sam", "", UserRole.Requester, Password, Password)
        Authentication.CreateUser("Ina Inactive", "ina", "", UserRole.Requester, Password, Password)
        Authentication.SetUserActive(FindUser("ina").UserId, False)
        SessionModule.EndSession()

        Run("Valid requester login", Sub() AreEqual(UserRole.Requester, Authentication.Authenticate("rita", Password).Role))
        Run("Valid officer login", Sub() AreEqual(UserRole.Officer, Authentication.Authenticate("officer", Password).Role))
        Run("Incorrect password is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.Authenticate("rita", "wrong"), "incorrect"))
        Run("Unknown user name is rejected with the same message",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.Authenticate("nobody", Password), "incorrect"))
        Run("Inactive account is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.Authenticate("ina", Password), "inactive"))
        Run("SQL injection in the user name does not work",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.Authenticate("' OR '1'='1' -- ", Password), "incorrect"))
        Run("Passwords are stored as BCrypt hashes",
            Sub() AreEqual(4, Convert.ToInt32(_db.Scalar("SELECT COUNT(*) FROM users WHERE password_hash LIKE '$2_$12$%'"))))
    End Sub

    Private Sub TestRequests()
        Section("Requests")
        SignIn("rita")
        Dim id = 0
        Run("A valid request is saved for the signed-in user with status Open",
            Sub()
                Dim before = Date.Now.AddSeconds(-5)
                id = Submit("Room 101", RequestPriority.Urgent)
                Dim request = Requests.GetRequest(id)
                AreEqual(RequestStatus.Open, request.Status)
                AreEqual(SessionModule.CurrentUser.UserId, request.ReportedBy)
                AreEqual("Unassigned", request.TechnicianText)
                IsTrue(Not request.ResolvedDate.HasValue)
                IsTrue(request.ReportedDate >= before AndAlso request.ReportedDate <= Date.Now.AddSeconds(5))
            End Sub)
        Run("Submitting writes the first history entry",
            Sub()
                Dim entry = Requests.GetHistory(id).Single()
                IsTrue(Not entry.OldStatus.HasValue)
                AreEqual(RequestStatus.Open, entry.NewStatus)
                AreEqual("Rita Requester", entry.ChangedByName)
            End Sub)

        Dim total = Count("maintenance_requests")
        Run("Missing location is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.SubmitRequest("  ", "HVAC", "The heater is broken", RequestPriority.Low), "Location"))
        Run("Missing description is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.SubmitRequest("Hall", "HVAC", "", RequestPriority.Low), "description"))
        Run("Short description is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.SubmitRequest("Hall", "HVAC", "broken", RequestPriority.Low), "at least"))
        Run("Missing category is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.SubmitRequest("Hall", "", "The heater is broken", RequestPriority.Low), "category"))
        Run("Missing priority is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.SubmitRequest("Hall", "HVAC", "The heater is broken", Nothing), "priority"))
        Run("Rejected requests are not saved", Sub() AreEqual(total, Count("maintenance_requests")))
        Run("Special characters are stored unchanged",
            Sub()
                Dim text = "Robert'); DROP TABLE users;-- ""quoted"" 100% é 漢 😀"
                AreEqual(text, Requests.GetRequest(Requests.SubmitRequest("Ünit 5_%", "Other", text, RequestPriority.Low)).IssueDescription)
            End Sub)

        SignIn("sam")
        Dim samId = Submit("Library", RequestPriority.Low)
        Run("Requesters see only their own requests",
            Sub()
                Dim mine = Requests.SearchMyRequests(New RequestFilter With {.ReportedBy = FindUserId("rita")})
                AreEqual(samId, mine.Single().RequestId)
            End Sub)
        Run("Requesters cannot open another user's request or its history",
            Sub()
                Throws(Of AccessDeniedException)(Sub() Requests.GetRequest(id))
                Throws(Of AccessDeniedException)(Sub() Requests.GetHistory(id))
                Throws(Of AccessDeniedException)(Sub() Requests.GetAssignments(id))
            End Sub)

        SignIn("officer")
        Run("Officers can search by ID and by location",
            Sub()
                AreEqual("Room 101", Requests.SearchAllRequests(New RequestFilter With {.SearchText = $"#{id}"}).
                         Single(Function(item) item.RequestId = id).Location)
                AreEqual(samId, Requests.SearchAllRequests(New RequestFilter With {.SearchText = "libr"}).Single().RequestId)
                AreEqual(1, Requests.SearchAllRequests(New RequestFilter With {.SearchText = "_%"}).Count)
            End Sub)
        Run("Officers can filter by priority, status and date",
            Sub()
                AreEqual(id, Requests.SearchAllRequests(New RequestFilter With {.Priority = RequestPriority.Urgent}).Single().RequestId)
                AreEqual(0, Requests.SearchAllRequests(New RequestFilter With {.Status = RequestStatus.Resolved}).Count)
                AreEqual(3, Requests.SearchAllRequests(New RequestFilter With {.FromDate = Date.Today, .ToDate = Date.Today}).Count)
                AreEqual(0, Requests.SearchAllRequests(New RequestFilter With {.ToDate = Date.Today.AddDays(-1)}).Count)
            End Sub)
    End Sub

    Private Sub TestAssignmentsAndStatus()
        Section("Assignment and status")
        SignIn("rita")
        Dim id = Submit("Room 202", RequestPriority.Medium)
        SignIn("officer")
        Dim active = Technicians.GetActiveTechnicians()
        Dim first = active(0)
        Dim second = active(1)
        Dim inactive = active(4)
        Technicians.SetTechnicianActive(inactive.TechnicianId, False)

        Run("Work cannot start without a technician",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.ChangeStatus(id, RequestStatus.InProgress, ""), "technician"))
        Run("Open cannot change directly to Resolved",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.ChangeStatus(id, RequestStatus.Resolved, "")))
        Run("An active technician can be assigned",
            Sub()
                Requests.AssignTechnician(id, first.TechnicianId, "First visit")
                AreEqual(first.TechnicianId, Requests.GetRequest(id).TechnicianId.Value)
            End Sub)
        Run("An inactive technician is not listed and cannot be assigned",
            Sub()
                IsTrue(Technicians.GetActiveTechnicians().All(Function(item) item.TechnicianId <> inactive.TechnicianId))
                Throws(Of BusinessRuleException)(Sub() Requests.AssignTechnician(id, inactive.TechnicianId, ""), "inactive")
                AreEqual(first.TechnicianId, Requests.GetRequest(id).TechnicianId.Value)
            End Sub)
        Run("An unknown technician cannot be assigned",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.AssignTechnician(id, 99999, "")))
        Run("Changing the technician keeps both assignments in the history",
            Sub()
                Requests.AssignTechnician(id, second.TechnicianId, "")
                Dim history = Requests.GetAssignments(id)
                AreEqual(2, history.Count)
                AreEqual(first.FullName, history(0).TechnicianName)
                AreEqual("First visit", history(0).Notes)
                AreEqual(second.FullName, history(1).TechnicianName)
                AreEqual("Olivia Officer", history(1).AssignedByName)
            End Sub)
        Run("The priority can be changed and is recorded",
            Sub()
                Requests.ChangePriority(id, RequestPriority.Urgent)
                AreEqual(RequestPriority.Urgent, Requests.GetRequest(id).Priority)
                AreEqual("Priority changed from Medium to Urgent.", Requests.GetHistory(id).Last().Comments)
            End Sub)
        Run("Open changes to In Progress",
            Sub()
                Requests.ChangeStatus(id, RequestStatus.InProgress, "Started")
                AreEqual(RequestStatus.InProgress, Requests.GetRequest(id).Status)
                IsTrue(Not Requests.GetRequest(id).ResolvedDate.HasValue)
            End Sub)
        Run("In Progress cannot go back to Open",
            Sub() Throws(Of BusinessRuleException)(Sub() Requests.ChangeStatus(id, RequestStatus.Open, "")))
        Run("In Progress changes to Resolved with a timestamp",
            Sub()
                Requests.ChangeStatus(id, RequestStatus.Resolved, "Fixed")
                Dim request = Requests.GetRequest(id)
                AreEqual(RequestStatus.Resolved, request.Status)
                IsTrue(request.ResolvedDate.HasValue AndAlso request.ResolvedDate.Value >= request.ReportedDate)
            End Sub)
        Run("A resolved request is final",
            Sub()
                Throws(Of BusinessRuleException)(Sub() Requests.ChangeStatus(id, RequestStatus.InProgress, ""), "reopened")
                Throws(Of BusinessRuleException)(Sub() Requests.AssignTechnician(id, first.TechnicianId, ""))
                Throws(Of BusinessRuleException)(Sub() Requests.ChangePriority(id, RequestPriority.Low))
            End Sub)
        Run("The history contains exactly the successful changes",
            Sub() AreEqual("New>Open, Open>Open, Open>In Progress, In Progress>Resolved",
                           String.Join(", ", Requests.GetHistory(id).Select(Function(item) $"{item.OldStatusText}>{item.NewStatusText}"))))
        Run("A failed history entry also undoes the status change",
            Sub()
                SignIn("rita")
                Dim other = Submit("Room 303", RequestPriority.Low)
                SignIn("officer")
                Requests.AssignTechnician(other, first.TechnicianId, "")
                ' User 99999 does not exist, so saving the history entry fails.
                Throws(Of DataAccessException)(Sub() Call New RequestRepository().ChangeStatus(other, RequestStatus.InProgress, 99999, ""))
                AreEqual(RequestStatus.Open, Requests.GetRequest(other).Status)
            End Sub)
        Run("Two officers starting the same request at once: only one succeeds",
            Sub()
                SignIn("rita")
                Dim other = Submit("Room 304", RequestPriority.Low)
                SignIn("officer")
                Requests.AssignTechnician(other, first.TechnicianId, "")
                Dim successes = 0
                Parallel.For(0, 4,
                    Sub(index)
                        Try
                            Requests.ChangeStatus(other, RequestStatus.InProgress, "")
                            Threading.Interlocked.Increment(successes)
                        Catch ex As BusinessRuleException
                        End Try
                    End Sub)
                AreEqual(1, successes)
                AreEqual(2, Requests.GetHistory(other).Count)
            End Sub)
    End Sub

    Private Sub TestTechnicians()
        Section("Technicians")
        SignIn("officer")
        Dim id = 0
        Run("A technician can be added, found and edited",
            Sub()
                id = Technicians.AddTechnician(New Technician("Tina Tech", "+254 711 222 333", "tina@example.com", "HVAC"))
                AreEqual(id, Technicians.SearchTechnicians("tina").Single().TechnicianId)
                Technicians.UpdateTechnician(New Technician(id, "Tina Technician", "", "", "Plumbing", True))
                Dim saved = Technicians.SearchTechnicians("Tina Technician").Single()
                AreEqual("Plumbing", saved.Specialization)
                AreEqual("", saved.Phone)
            End Sub)
        Run("A missing name is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Technicians.AddTechnician(New Technician(" ", "", "", "HVAC")), "name"))
        For Each phone In {"abc", "12345", "+254 700 000 101 x9", "1234567890123456"}
            Dim value = phone
            Run($"Invalid phone number '{value}' is rejected",
                Sub() Throws(Of BusinessRuleException)(Sub() Technicians.AddTechnician(New Technician("A", value, "", "HVAC")), "phone"))
        Next
        Run("Deactivating a technician keeps requests and assignment history",
            Sub()
                SignIn("rita")
                Dim request = Submit("Gym", RequestPriority.Low)
                SignIn("officer")
                Requests.AssignTechnician(request, id, "")
                Technicians.SetTechnicianActive(id, False)
                AreEqual("Tina Technician", Requests.GetRequest(request).TechnicianText)
                AreEqual("Tina Technician", Requests.GetAssignments(request).Single().TechnicianName)
                Technicians.SetTechnicianActive(id, True)
                IsTrue(Technicians.SearchTechnicians("Tina").Single().IsActive)
            End Sub)
    End Sub

    Private Sub TestUserManagement()
        Section("User accounts")
        SignIn("officer")
        Run("Duplicate user names are rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.CreateUser("R", "RITA", "", UserRole.Requester, Password, Password), "in use"))
        Run("Weak and mismatched passwords are rejected",
            Sub()
                Throws(Of BusinessRuleException)(Sub() Authentication.CreateUser("R", "new1", "", UserRole.Requester, "short1", "short1"))
                Throws(Of BusinessRuleException)(Sub() Authentication.CreateUser("R", "new1", "", UserRole.Requester, "onlyletters", "onlyletters"))
                Throws(Of BusinessRuleException)(Sub() Authentication.CreateUser("R", "new1", "", UserRole.Requester, Password, Password & "x"), "same")
            End Sub)
        Run("Officers cannot deactivate themselves",
            Sub() Throws(Of BusinessRuleException)(Sub() Authentication.SetUserActive(SessionModule.CurrentUser.UserId, False)))
        Run("Users can change their own password",
            Sub()
                SignIn("sam")
                Throws(Of BusinessRuleException)(Sub() Authentication.ChangeOwnPassword("wrong", "Another1x", "Another1x"), "current")
                Authentication.ChangeOwnPassword(Password, "Another1x", "Another1x")
                Authentication.Authenticate("sam", "Another1x")
                Throws(Of BusinessRuleException)(Sub() Authentication.Authenticate("sam", Password))
            End Sub)
        Run("Officers can reset a password",
            Sub()
                SignIn("officer")
                Authentication.ResetPassword(FindUserId("sam"), Password, Password)
                Authentication.Authenticate("sam", Password)
            End Sub)
        Run("An account deactivated during a session can no longer make changes",
            Sub()
                SignIn("sam")
                _db.Scalar("UPDATE users SET is_active = FALSE WHERE username = 'sam'")
                Throws(Of AccessDeniedException)(Sub() Submit("Attic", RequestPriority.Low), "active")
                _db.Scalar("UPDATE users SET is_active = TRUE WHERE username = 'sam'")
            End Sub)
    End Sub

    Private Sub TestReports()
        Section("Reports")
        ' Known data in January 2020, away from the requests created by the other tests.
        Dim userId = FindUserId("rita")
        _db.Scalar("INSERT INTO maintenance_requests (location, category, issue_description, reported_by, reported_date, technician_id, priority, status, resolved_date) VALUES " &
            $"('=1+1, ""A""', 'HVAC', 'Report data', {userId}, '2020-01-10 08:00:00', 1, 'LOW', 'RESOLVED', '2020-01-10 20:00:00'), " &
            $"('B', 'HVAC', 'Report data', {userId}, '2020-01-15 23:59:59', 1, 'URGENT', 'RESOLVED', '2020-01-17 11:59:59'), " &
            $"('C', 'HVAC', 'Report data', {userId}, '2020-01-20 00:00:00', 2, 'URGENT', 'IN_PROGRESS', NULL), " &
            $"('D', 'HVAC', 'Report data', {userId}, '2020-01-31 10:00:00', NULL, 'MEDIUM', 'OPEN', NULL)")
        SignIn("officer")
        Dim january = Reports.GetReport(#2020-01-01#, #2020-01-31#)

        Run("Counts by status are correct",
            Sub() AreEqual("4 1 1 2", $"{january.Summary.TotalCount} {january.Summary.OpenCount} {january.Summary.InProgressCount} {january.Summary.ResolvedCount}"))
        Run("Counts by priority are correct",
            Sub() AreEqual("1 1 2", $"{january.Summary.LowCount} {january.Summary.MediumCount} {january.Summary.UrgentCount}"))
        Run("Average resolution time uses resolved requests only: (12 h + 36 h) / 2 = 24 h = 1 day",
            Sub()
                AreEqual(24.0, january.Summary.AverageResolutionTime.Value.TotalHours)
                AreEqual(1.0, january.Summary.AverageResolutionTime.Value.TotalDays)
            End Sub)
        Run("The date range includes the whole first and last day",
            Sub()
                AreEqual("B", Reports.GetReport(#2020-01-15#, #2020-01-15#).Resolutions.Single().Location)
                AreEqual(1, Reports.GetReport(#2020-01-20#, #2020-01-20#).Summary.TotalCount)
                AreEqual(0, Reports.GetReport(#2020-02-01#, #2020-02-28#).Summary.TotalCount)
            End Sub)
        Run("No resolved requests gives no average instead of an error",
            Sub() IsTrue(Not Reports.GetReport(#2020-01-20#, #2020-01-20#).Summary.AverageResolutionTime.HasValue))
        Run("A reversed date range is rejected",
            Sub() Throws(Of BusinessRuleException)(Sub() Reports.GetReport(#2020-02-01#, #2020-01-01#)))
        Run("Technician performance is correct",
            Sub()
                Dim rows = january.Technicians.Where(Function(item) item.AssignedCount > 0).ToList()
                AreEqual("2/2/0 1/0/1", String.Join(" ", rows.Select(Function(item) $"{item.AssignedCount}/{item.ResolvedCount}/{item.ActiveCount}")))
            End Sub)
        Run("Overall counts match the tables",
            Sub()
                Dim overall = Reports.GetOverallSummary()
                AreEqual(Count("maintenance_requests"), overall.TotalCount)
                AreEqual(overall.TotalCount, overall.LowCount + overall.MediumCount + overall.UrgentCount)
            End Sub)
        Run("Recent activity contains status changes and assignments, newest first",
            Sub()
                Dim activity = Reports.GetRecentActivity(50)
                IsTrue(activity.Any(Function(item) item.Description.StartsWith("Assigned to")))
                IsTrue(activity.Any(Function(item) item.Description = "Status changed to Resolved"))
                IsTrue(activity.Zip(activity.Skip(1)).All(Function(pair) pair.First.OccurredAt >= pair.Second.OccurredAt))
                AreEqual(3, Reports.GetRecentActivity(3).Count)
            End Sub)
        Run("CSV export escapes text and neutralises formulas",
            Sub()
                Dim filePath = Path.Combine(Path.GetTempPath(), $"fmd-test-{Guid.NewGuid():N}.csv")
                Try
                    Reports.ExportToCsv(january, filePath)
                    Dim csv = File.ReadAllText(filePath)
                    IsTrue(csv.Contains("""'=1+1, """"A"""""""))
                    IsTrue(csv.Contains("Average (hours),24.00"))
                    IsTrue(csv.Contains("Total requests,4"))
                Finally
                    File.Delete(filePath)
                End Try
            End Sub)
        Run("Every example query in the SQL script works",
            Sub()
                Dim queries = _db.ExampleQueries()
                AreEqual(7, queries.Length)
                For Each query In queries
                    _db.Scalar(query)
                Next
            End Sub)
    End Sub

    Private Sub TestPermissions()
        Section("Permissions")
        SignIn("rita")
        Dim id = Requests.SearchMyRequests(New RequestFilter()).First().RequestId
        Dim officerActions As New Dictionary(Of String, Action) From {
            {"view all requests", Sub() Requests.SearchAllRequests(New RequestFilter())},
            {"assign technicians", Sub() Requests.AssignTechnician(id, 1, "")},
            {"change priorities", Sub() Requests.ChangePriority(id, RequestPriority.Low)},
            {"change statuses", Sub() Requests.ChangeStatus(id, RequestStatus.InProgress, "")},
            {"list technicians", Sub() Technicians.SearchTechnicians("")},
            {"add technicians", Sub() Technicians.AddTechnician(New Technician("A", "", "", "HVAC"))},
            {"deactivate technicians", Sub() Technicians.SetTechnicianActive(1, False)},
            {"open reports", Sub() Reports.GetReport(Nothing, Nothing)},
            {"list users", Sub() Authentication.GetUsers()},
            {"add users", Sub() Authentication.CreateUser("A", "aaa", "", UserRole.Officer, Password, Password)},
            {"reset passwords", Sub() Authentication.ResetPassword(1, Password, Password)}}
        For Each item In officerActions
            Run($"Requesters cannot {item.Key}", Sub() Throws(Of AccessDeniedException)(item.Value))
        Next
        SessionModule.EndSession()
        Run("Nothing works without signing in",
            Sub()
                Throws(Of AccessDeniedException)(Sub() Requests.GetRequest(id))
                Throws(Of AccessDeniedException)(Sub() Submit("Hall", RequestPriority.Low))
            End Sub)
        For Each statement In {"UPDATE request_history SET comments = 'x'", "DELETE FROM request_history",
                               "UPDATE technician_assignments SET notes = 'x'", "DELETE FROM maintenance_requests"}
            Dim sql = statement
            Run($"The application's database account cannot run: {sql}",
                Sub() Throws(Of DataAccessException)(
                    Sub() DatabaseConnection.Execute(
                        Function(connection)
                            Using command As New MySqlCommand(sql, connection)
                                Return command.ExecuteNonQuery()
                            End Using
                        End Function), "permissions"))
        Next
    End Sub

    Private Sub TestConfiguration()
        Section("Configuration and connection errors")
        Dim good = _db.AppConnection
        Run("A wrong database password gives a clear message without technical details",
            Sub()
                DatabaseConnection.Configure(New MySqlConnectionStringBuilder(good) With {.Password = "wrong"}.ConnectionString)
                Throws(Of DataAccessException)(Sub() DatabaseConnection.EnsureSchemaExists(), "user name or password")
            End Sub)
        Run("An unreachable server gives a clear message",
            Sub()
                DatabaseConnection.Configure(New MySqlConnectionStringBuilder(good) With {.Port = 1, .ConnectionTimeout = 3}.ConnectionString)
                Throws(Of DataAccessException)(Sub() DatabaseConnection.EnsureSchemaExists(), "cannot be reached")
            End Sub)
        DatabaseConnection.Configure(good)

        Dim folder = Directory.CreateTempSubdirectory("fmd-test-").FullName
        Try
            Run("A missing settings file is reported",
                Sub() Throws(Of DataAccessException)(Sub() AppConfiguration.LoadConnectionString(folder), "missing"))
            Run("A damaged settings file is reported",
                Sub()
                    File.WriteAllText(Path.Combine(folder, "appsettings.json"), "{ ""Database"": { ")
                    Throws(Of DataAccessException)(Sub() AppConfiguration.LoadConnectionString(folder), "could not be read")
                End Sub)
            Run("appsettings.local.json overrides appsettings.json",
                Sub()
                    File.WriteAllText(Path.Combine(folder, "appsettings.local.json"),
                        "{""Database"":{""Server"":""db1"",""Port"":3307,""Name"":""n"",""User"":""u"",""Password"":""p""}}")
                    AreEqual("db1", New MySqlConnectionStringBuilder(AppConfiguration.LoadConnectionString(folder)).Server)
                End Sub)
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    ' ---- Helpers ----

    Private Sub SignIn(username As String)
        SessionModule.StartSession(FindUser(username))
    End Sub

    Private Function FindUser(username As String) As User
        Return New UserRepository().FindForLogin(username).Account
    End Function

    Private Function FindUserId(username As String) As Integer
        Return FindUser(username).UserId
    End Function

    Private Function Submit(location As String, priority As RequestPriority) As Integer
        Return Requests.SubmitRequest(location, "Electrical", "The lights do not work.", priority)
    End Function

    Private Function Count(table As String) As Integer
        Return Convert.ToInt32(_db.Scalar($"SELECT COUNT(*) FROM {table}"))
    End Function

    Private Sub Section(name As String)
        Console.WriteLine()
        Console.WriteLine(name)
    End Sub

    Private Sub Run(name As String, test As Action)
        Try
            test()
            _passed += 1
            Console.WriteLine($"  PASS  {name}")
        Catch ex As Exception
            _failed += 1
            Console.WriteLine($"  FAIL  {name}{Environment.NewLine}        {ex.GetType().Name}: {ex.Message}")
        End Try
    End Sub

    Private Sub IsTrue(condition As Boolean)
        If Not condition Then Throw New InvalidOperationException("The condition is not true.")
    End Sub

    Private Sub AreEqual(Of T)(expected As T, actual As T)
        If Not EqualityComparer(Of T).Default.Equals(expected, actual) Then
            Throw New InvalidOperationException($"Expected '{expected}' but got '{actual}'.")
        End If
    End Sub

    Private Sub Throws(Of TException As Exception)(action As Action, Optional messagePart As String = "")
        Try
            action()
        Catch ex As TException
            If ex.Message.Contains(messagePart, StringComparison.OrdinalIgnoreCase) Then Return
            Throw New InvalidOperationException($"The message does not contain '{messagePart}': {ex.Message}")
        End Try
        Throw New InvalidOperationException($"Expected {GetType(TException).Name}, but nothing was thrown.")
    End Sub

End Module
