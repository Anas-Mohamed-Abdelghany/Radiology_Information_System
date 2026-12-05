-- Radiology Information System - Phase 1 seed data.
-- Run after 01_schema.sql.
--
-- Demo login for all 3 staff accounts:  password  Radiology#2026
-- Passwords are hashed with bcrypt by PostgreSQL's pgcrypto extension
-- (crypt + gen_salt('bf')). The hashes are valid for BCrypt.Net in the backend.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

INSERT INTO staff (email, password_hash, full_name, role) VALUES
('sara.hassan@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Dr. Sara Hassan', 'Radiologist'),
('omar.khaled@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Omar Khaled',     'Technician'),
('mona.adel@radiology.local',   crypt('Radiology#2026', gen_salt('bf', 10)), 'Mona Adel',       'Receptionist')
ON CONFLICT (email) DO NOTHING;

INSERT INTO patients (full_name, date_of_birth, contact_info, photo_path)
SELECT * FROM (VALUES
    ('Ahmed Mostafa', DATE '1985-03-12', '01012345601', ''),
    ('Nour Ibrahim',  DATE '1992-07-25', '01012345602', ''),
    ('Youssef Samir', DATE '1978-11-02', '01012345603', ''),
    ('Laila Fathy',   DATE '2001-01-18', '01012345604', ''),
    ('Karim Nabil',   DATE '1969-09-30', '01012345605', ''),
    ('Hana Tarek',    DATE '1995-05-07', '01012345606', ''),
    ('Mahmoud Ali',   DATE '1983-12-21', '01012345607', ''),
    ('Salma Reda',    DATE '1999-04-14', '01012345608', ''),
    ('Tamer Wael',    DATE '1974-08-09', '01012345609', ''),
    ('Dina Magdy',    DATE '1988-02-27', '01012345610', ''),
    ('Hossam Emad',   DATE '1962-10-16', '01012345611', ''),
    ('Rania Yasser',  DATE '2005-06-03', '01012345612', '')
) AS seed(full_name, date_of_birth, contact_info, photo_path)
WHERE NOT EXISTS (SELECT 1 FROM patients);
