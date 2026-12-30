-- =====================================================================
--  FACILITIES MAINTENANCE REQUEST DESK
--  Database creation script (MySQL Server 8.0.16 or newer)
--
--  Run in MySQL Workbench:
--    File > Open SQL Script > select this file > click the lightning bolt.
--
--  The script can be run again safely: existing tables and data are kept.
-- =====================================================================

CREATE DATABASE IF NOT EXISTS facilities_maintenance_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;

USE facilities_maintenance_db;

-- ---------------------------------------------------------------------
-- TABLE 1: users
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS users (
    user_id        INT           NOT NULL AUTO_INCREMENT,
    full_name      VARCHAR(100)  NOT NULL,
    username       VARCHAR(50)   NOT NULL,
    email          VARCHAR(100)  NULL,
    password_hash  VARCHAR(255)  NOT NULL,
    role           ENUM('REQUESTER','OFFICER') NOT NULL,
    is_active      BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_users PRIMARY KEY (user_id),
    CONSTRAINT uq_users_username UNIQUE (username),
    CONSTRAINT uq_users_email UNIQUE (email),
    -- Every BCrypt hash is exactly 60 characters and starts with $2.
    -- This stops a plain-text password from being stored by mistake.
    CONSTRAINT ck_users_password_hash
        CHECK (CHAR_LENGTH(password_hash) = 60 AND password_hash LIKE '$2%')
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- TABLE 2: technicians
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS technicians (
    technician_id   INT           NOT NULL AUTO_INCREMENT,
    full_name       VARCHAR(100)  NOT NULL,
    phone           VARCHAR(20)   NULL,
    email           VARCHAR(100)  NULL,
    specialization  VARCHAR(100)  NULL,
    is_active       BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_technicians PRIMARY KEY (technician_id),
    CONSTRAINT ck_technicians_name CHECK (CHAR_LENGTH(TRIM(full_name)) > 0),
    INDEX ix_technicians_active_name (is_active, full_name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- TABLE 3: maintenance_requests
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS maintenance_requests (
    request_id         INT           NOT NULL AUTO_INCREMENT,
    location           VARCHAR(150)  NOT NULL,
    category           VARCHAR(50)   NOT NULL,
    issue_description  TEXT          NOT NULL,
    reported_by        INT           NOT NULL,
    reported_date      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    technician_id      INT           NULL,
    priority           ENUM('LOW','MEDIUM','URGENT') NOT NULL DEFAULT 'MEDIUM',
    status             ENUM('OPEN','IN_PROGRESS','RESOLVED') NOT NULL DEFAULT 'OPEN',
    resolved_date      DATETIME      NULL,
    CONSTRAINT pk_maintenance_requests PRIMARY KEY (request_id),
    CONSTRAINT fk_requests_reported_by
        FOREIGN KEY (reported_by) REFERENCES users (user_id),
    CONSTRAINT fk_requests_technician
        FOREIGN KEY (technician_id) REFERENCES technicians (technician_id),
    CONSTRAINT ck_requests_location
        CHECK (CHAR_LENGTH(TRIM(location)) > 0),
    -- Work cannot start, or be finished, without a technician.
    CONSTRAINT ck_requests_technician_required
        CHECK (status = 'OPEN' OR technician_id IS NOT NULL),
    -- Resolved requests, and only those, have a resolution timestamp.
    CONSTRAINT ck_requests_resolved_date
        CHECK ((status = 'RESOLVED') = (resolved_date IS NOT NULL)),
    CONSTRAINT ck_requests_date_order
        CHECK (resolved_date IS NULL OR resolved_date >= reported_date),
    INDEX ix_requests_status (status),
    INDEX ix_requests_priority (priority),
    INDEX ix_requests_reported_date (reported_date),
    INDEX ix_requests_reporter_date (reported_by, reported_date),
    INDEX ix_requests_technician_status (technician_id, status)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- TABLE 4: request_history   (audit trail of status changes)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS request_history (
    history_id  INT          NOT NULL AUTO_INCREMENT,
    request_id  INT          NOT NULL,
    old_status  VARCHAR(30)  NULL,
    new_status  VARCHAR(30)  NOT NULL,
    changed_by  INT          NOT NULL,
    comments    TEXT         NULL,
    changed_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT pk_request_history PRIMARY KEY (history_id),
    CONSTRAINT fk_history_request
        FOREIGN KEY (request_id) REFERENCES maintenance_requests (request_id),
    CONSTRAINT fk_history_changed_by
        FOREIGN KEY (changed_by) REFERENCES users (user_id),
    INDEX ix_history_request_date (request_id, changed_at),
    INDEX ix_history_changed_at (changed_at)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- TABLE 5: technician_assignments   (every assignment ever made)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS technician_assignments (
    assignment_id  INT       NOT NULL AUTO_INCREMENT,
    request_id     INT       NOT NULL,
    technician_id  INT       NOT NULL,
    assigned_by    INT       NOT NULL,
    assigned_at    DATETIME  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    notes          TEXT      NULL,
    CONSTRAINT pk_technician_assignments PRIMARY KEY (assignment_id),
    CONSTRAINT fk_assignments_request
        FOREIGN KEY (request_id) REFERENCES maintenance_requests (request_id),
    CONSTRAINT fk_assignments_technician
        FOREIGN KEY (technician_id) REFERENCES technicians (technician_id),
    CONSTRAINT fk_assignments_assigned_by
        FOREIGN KEY (assigned_by) REFERENCES users (user_id),
    INDEX ix_assignments_request_date (request_id, assigned_at),
    INDEX ix_assignments_assigned_at (assigned_at)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- SAMPLE TECHNICIANS   (inserted only when the table is empty)
-- ---------------------------------------------------------------------
INSERT INTO technicians (full_name, phone, email, specialization, is_active)
SELECT s.full_name, s.phone, s.email, s.specialization, s.is_active
FROM (
    SELECT 'Daniel Otieno' AS full_name, '+254 700 000 101' AS phone,
           'daniel.otieno@example.com' AS email, 'Electrical' AS specialization, TRUE AS is_active
    UNION ALL SELECT 'Grace Wanjiku', '+254 700 000 102', 'grace.wanjiku@example.com', 'Plumbing', TRUE
    UNION ALL SELECT 'Peter Kamau',   '+254 700 000 103', 'peter.kamau@example.com',   'Carpentry', TRUE
    UNION ALL SELECT 'Amina Hassan',  '+254 700 000 104', 'amina.hassan@example.com',  'HVAC', TRUE
    UNION ALL SELECT 'Brian Mutua',   '+254 700 000 105', 'brian.mutua@example.com',   'General Maintenance', TRUE
) AS s
WHERE NOT EXISTS (SELECT 1 FROM technicians);

-- =====================================================================
-- CREATING THE INITIAL ADMINISTRATOR (MAINTENANCE OFFICER) ACCOUNT
--
-- No account and no password is stored in this script, on purpose.
--
--   1. Run this script.
--   2. Start the application. When the database has no maintenance
--      officer, it opens the "Create the first officer account" screen.
--   3. Choose a user name and password. The application hashes the
--      password with BCrypt and stores only the hash.
--   4. That screen never appears again once an officer exists. Officers
--      add all other accounts from the "User Accounts" page.
--
-- Do this right after installation, before giving other people access.
-- =====================================================================

-- =====================================================================
-- RECOMMENDED: A LIMITED DATABASE ACCOUNT FOR THE APPLICATION
--
-- Do not let the application connect as root. Select the lines between
-- the comment marks, replace the password, and run them once.
-- The account cannot delete anything, and it cannot change audit records.
-- =====================================================================
/*
CREATE USER 'fmd_app'@'localhost' IDENTIFIED BY 'REPLACE_WITH_A_STRONG_PASSWORD';
GRANT SELECT, INSERT, UPDATE ON facilities_maintenance_db.users                  TO 'fmd_app'@'localhost';
GRANT SELECT, INSERT, UPDATE ON facilities_maintenance_db.technicians            TO 'fmd_app'@'localhost';
GRANT SELECT, INSERT, UPDATE ON facilities_maintenance_db.maintenance_requests   TO 'fmd_app'@'localhost';
GRANT SELECT, INSERT         ON facilities_maintenance_db.request_history        TO 'fmd_app'@'localhost';
GRANT SELECT, INSERT         ON facilities_maintenance_db.technician_assignments TO 'fmd_app'@'localhost';
*/

-- =====================================================================
-- USEFUL QUERIES
-- Select one query between the comment marks and run the selection
-- (Ctrl+Shift+Enter in MySQL Workbench).
-- =====================================================================
/*
-- 1. All requests
SELECT r.request_id, r.location, r.category, r.issue_description,
       u.full_name AS reported_by, r.reported_date, r.priority,
       t.full_name AS technician, r.status, r.resolved_date
FROM maintenance_requests r
JOIN users u ON u.user_id = r.reported_by
LEFT JOIN technicians t ON t.technician_id = r.technician_id
ORDER BY r.reported_date DESC;

-- 2. Open requests, most urgent first
SELECT request_id, location, category, priority, reported_date
FROM maintenance_requests
WHERE status = 'OPEN'
ORDER BY priority DESC, reported_date;

-- 3. Requests belonging to one user (change the user name)
SELECT r.request_id, r.location, r.category, r.priority, r.status, r.reported_date
FROM maintenance_requests r
JOIN users u ON u.user_id = r.reported_by
WHERE u.username = 'someone'
ORDER BY r.reported_date DESC;

-- 4. Requests currently assigned to one technician (change the ID)
SELECT request_id, location, category, priority, status, reported_date
FROM maintenance_requests
WHERE technician_id = 1
ORDER BY reported_date DESC;

-- 5. Average resolution time (resolved requests only)
SELECT COUNT(*) AS resolved_requests,
       ROUND(AVG(TIMESTAMPDIFF(SECOND, reported_date, resolved_date)) / 3600, 2)  AS average_hours,
       ROUND(AVG(TIMESTAMPDIFF(SECOND, reported_date, resolved_date)) / 86400, 2) AS average_days
FROM maintenance_requests
WHERE status = 'RESOLVED';

-- 6. Number of requests by status
SELECT status, COUNT(*) AS total FROM maintenance_requests GROUP BY status ORDER BY status;

-- 7. Number of requests by priority
SELECT priority, COUNT(*) AS total FROM maintenance_requests GROUP BY priority ORDER BY priority;
*/
