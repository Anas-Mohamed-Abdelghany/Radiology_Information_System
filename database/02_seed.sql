-- Radiology Information System - Phase 1 seed data.
-- Run after 01_schema.sql.
--
-- Demo login for all 3 staff accounts:  password  Radiology#2026
-- Passwords are hashed with bcrypt by PostgreSQL's pgcrypto extension
-- (crypt + gen_salt('bf')). The hashes are valid for BCrypt.Net in the backend.
--
-- Seeded patients share four avatar files tracked in Git:
--   backend/wwwroot/uploads/patients/sample-1.png ... sample-4.png
-- FileStorageService never deletes a file whose name starts with "sample-",
-- so editing or deleting one seeded patient cannot break the others.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

INSERT INTO staff (email, password_hash, full_name, role) VALUES
('sara.hassan@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Dr. Sara Hassan', 'Radiologist'),
('omar.khaled@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Omar Khaled',     'Technician'),
('mona.adel@radiology.local',   crypt('Radiology#2026', gen_salt('bf', 10)), 'Mona Adel',       'Receptionist')
ON CONFLICT (email) DO NOTHING;

INSERT INTO patients (full_name, date_of_birth, contact_info, photo_path)
SELECT * FROM (VALUES
    ('Ahmed Mostafa', DATE '1985-03-12', '01012345601', '/uploads/patients/sample-1.png'),
    ('Nour Ibrahim',  DATE '1992-07-25', '01012345602', '/uploads/patients/sample-2.png'),
    ('Youssef Samir', DATE '1978-11-02', '01012345603', '/uploads/patients/sample-3.png'),
    ('Laila Fathy',   DATE '2001-01-18', '01012345604', '/uploads/patients/sample-4.png'),
    ('Karim Nabil',   DATE '1969-09-30', '01012345605', '/uploads/patients/sample-1.png'),
    ('Hana Tarek',    DATE '1995-05-07', '01012345606', '/uploads/patients/sample-2.png'),
    ('Mahmoud Ali',   DATE '1983-12-21', '01012345607', '/uploads/patients/sample-3.png'),
    ('Salma Reda',    DATE '1999-04-14', '01012345608', '/uploads/patients/sample-4.png'),
    ('Tamer Wael',    DATE '1974-08-09', '01012345609', '/uploads/patients/sample-1.png'),
    ('Dina Magdy',    DATE '1988-02-27', '01012345610', '/uploads/patients/sample-2.png'),
    ('Hossam Emad',   DATE '1962-10-16', '01012345611', '/uploads/patients/sample-3.png'),
    ('Rania Yasser',  DATE '2005-06-03', '01012345612', '/uploads/patients/sample-4.png')
) AS seed(full_name, date_of_birth, contact_info, photo_path)
WHERE NOT EXISTS (SELECT 1 FROM patients);

-- Re-run safety: a database seeded by an earlier version of this script has
-- photo_path = '' on every seeded row. Fill those in so the demo never shows
-- "No photo" for sample data. Real uploads (a /uploads/patients/<guid> path)
-- are left untouched.
UPDATE patients p
SET photo_path = s.photo_path
FROM (VALUES
    ('Ahmed Mostafa', DATE '1985-03-12', '/uploads/patients/sample-1.png'),
    ('Nour Ibrahim',  DATE '1992-07-25', '/uploads/patients/sample-2.png'),
    ('Youssef Samir', DATE '1978-11-02', '/uploads/patients/sample-3.png'),
    ('Laila Fathy',   DATE '2001-01-18', '/uploads/patients/sample-4.png'),
    ('Karim Nabil',   DATE '1969-09-30', '/uploads/patients/sample-1.png'),
    ('Hana Tarek',    DATE '1995-05-07', '/uploads/patients/sample-2.png'),
    ('Mahmoud Ali',   DATE '1983-12-21', '/uploads/patients/sample-3.png'),
    ('Salma Reda',    DATE '1999-04-14', '/uploads/patients/sample-4.png'),
    ('Tamer Wael',    DATE '1974-08-09', '/uploads/patients/sample-1.png'),
    ('Dina Magdy',    DATE '1988-02-27', '/uploads/patients/sample-2.png'),
    ('Hossam Emad',   DATE '1962-10-16', '/uploads/patients/sample-3.png'),
    ('Rania Yasser',  DATE '2005-06-03', '/uploads/patients/sample-4.png')
) AS s(full_name, date_of_birth, photo_path)
WHERE p.full_name = s.full_name
  AND p.date_of_birth = s.date_of_birth
  AND p.photo_path = '';
