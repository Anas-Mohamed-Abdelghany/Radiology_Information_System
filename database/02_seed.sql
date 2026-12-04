-- Radiology Information System - Phase 1 seed data.
-- Run after 01_schema.sql. Safe to re-run.

-- TODO (Member 1): replace the placeholder password hash with a real BCrypt hash.
INSERT INTO staff (username, password_hash, full_name, role)
VALUES ('admin', 'REPLACE_WITH_BCRYPT_HASH', 'System Administrator', 'Admin')
ON CONFLICT (username) DO NOTHING;

INSERT INTO patients (full_name, date_of_birth, contact_info, photo_path)
SELECT * FROM (VALUES
    ('Nguyen Van An',   DATE '1985-04-12', '0901 234 567', ''),
    ('Tran Thi Binh',   DATE '1992-09-30', '0912 345 678', ''),
    ('Le Van Cuong',    DATE '1978-01-05', '0923 456 789', ''),
    ('Pham Thi Dung',   DATE '2001-06-21', '0934 567 890', ''),
    ('Hoang Van Em',    DATE '1969-11-17', '0945 678 901', ''),
    ('Vo Thi Phuong',   DATE '1995-02-08', '0956 789 012', ''),
    ('Do Van Giang',    DATE '1988-07-25', '0967 890 123', '')
) AS seed(full_name, date_of_birth, contact_info, photo_path)
WHERE NOT EXISTS (SELECT 1 FROM patients);
