-- Radiology Information System - Phase 1 + Phase 2 seed data.
-- Run after database/schema.sql.
--
-- Demo login for all seeded accounts: password Radiology#2026
-- Passwords are hashed with bcrypt by PostgreSQL's pgcrypto extension
-- (crypt + gen_salt('bf')). The hashes are valid for BCrypt.Net in the backend.
--
-- Seeded patients share four avatar files tracked in Git:
--   backend/wwwroot/uploads/patients/sample-1.png ... sample-4.png
-- FileStorageService never deletes a file whose name starts with "sample-",
-- so editing or deleting one seeded patient cannot break the others.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

INSERT INTO users (email, password_hash, full_name, role) VALUES
('sara.hassan@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Dr. Sara Hassan', 'Doctor'),
('omar.khaled@radiology.local', crypt('Radiology#2026', gen_salt('bf', 10)), 'Omar Khaled',     'Staff'),
('mona.adel@radiology.local',   crypt('Radiology#2026', gen_salt('bf', 10)), 'Mona Adel',       'Admin'),
('patient@radiology.local',     crypt('Radiology#2026', gen_salt('bf', 10)), 'Demo Patient',    'Patient')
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

UPDATE patients
SET user_id = (SELECT user_id FROM users WHERE email = 'patient@radiology.local')
WHERE patient_id = (SELECT MIN(patient_id) FROM patients)
  AND user_id IS NULL;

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

-- Phase 2 (Person 2): radiology workflow journeys for five of the seeded patients,
-- dated in the past so the profile timeline reads like real history.
-- Idempotent with the same guard style as the patients above: skipped entirely
-- when radiology_workflows already has rows, so running this script twice is safe.
-- created_by_user_id is resolved from the seeded radiologist's email, so it stays
-- correct even if staff ids are not 1/2/3 on an existing database.
INSERT INTO radiology_workflows
    (patient_id, doctor_id, doctor_name, stage, scan_type, outcome, notes, visit_date, created_by_user_id)
SELECT seed.patient_id,
       NULL::INT,
       seed.doctor_name,
       seed.stage,
       seed.scan_type,
       seed.outcome,
       seed.notes,
       seed.visit_date,
       (SELECT user_id FROM users WHERE email = 'sara.hassan@radiology.local')
FROM (VALUES
    -- Ahmed Mostafa (1): chest pain, plain film, full four-stage journey
    (1, 'Dr. Mahmoud Farid', 'Scan Request',   'X-Ray', '',            'Persistent cough for 3 weeks; PA and lateral chest requested.',      DATE '2026-06-03'),
    (1, 'Dr. Sara Hassan',   'Scan Performed', 'X-Ray', 'PA and lateral views completed.', 'Patient tolerated the procedure well.',          DATE '2026-06-05'),
    (1, 'Dr. Sara Hassan',   'Report Ready',   'X-Ray', 'No acute infiltrate. Mild cardiomegaly.', 'Report released to the referring clinician.', DATE '2026-06-08'),
    (1, 'Dr. Sara Hassan',   'Follow-up',      'X-Ray', 'Symptoms resolved.',              'Clinical follow-up; no repeat imaging needed.',   DATE '2026-07-02'),

    -- Nour Ibrahim (2): CT abdomen and pelvis
    (2, 'Dr. Mahmoud Farid', 'Scan Request',   'CT',    '',            'Right lower quadrant pain; CT abdomen and pelvis requested.',         DATE '2026-07-19'),
    (2, 'Dr. Sara Hassan',   'Scan Performed', 'CT',    'CT abdomen and pelvis completed with IV contrast.', 'Contrast tolerated, no reaction.',        DATE '2026-07-20'),
    (2, 'Dr. Sara Hassan',   'Report Ready',   'CT',    'Appendix normal. Mild colonic wall thickening.', 'Report sent to the emergency department.', DATE '2026-07-22'),
    (2, 'Dr. Sara Hassan',   'Follow-up',      'CT',    'Symptoms settled without intervention.', 'Outpatient review; no further imaging.',      DATE '2026-08-15'),

    -- Youssef Samir (3): MRI right knee
    (3, 'Dr. Mahmoud Farid', 'Scan Request',   'MRI',   '',            'Chronic right knee pain; MRI right knee without contrast.',           DATE '2026-08-11'),
    (3, 'Dr. Sara Hassan',   'Scan Performed', 'MRI',   'MRI right knee completed (T1, T2, PD fat-sat).', 'Minor patient movement; images diagnostic.', DATE '2026-08-18'),
    (3, 'Dr. Sara Hassan',   'Report Ready',   'MRI',   'Grade II medial meniscal tear. No ligament injury.', 'Report shared with the orthopaedic clinic.', DATE '2026-08-20'),
    (3, 'Dr. Sara Hassan',   'Follow-up',      'MRI',   'Starting physiotherapy; re-scan not required.', 'Planned clinical review in 6 weeks.',        DATE '2026-09-29'),

    -- Laila Fathy (4): abdominal ultrasound (three stages so far)
    (4, 'Dr. Mahmoud Farid', 'Scan Request',   'Ultrasound', '',        'Right upper quadrant pain; abdominal ultrasound requested.',           DATE '2026-09-30'),
    (4, 'Dr. Sara Hassan',   'Scan Performed', 'Ultrasound', 'Complete abdominal ultrasound performed.', 'Fasting since midnight; gallbladder well seen.', DATE '2026-10-06'),
    (4, 'Dr. Sara Hassan',   'Report Ready',   'Ultrasound', 'Normal liver, gallbladder and kidneys. No free fluid.', 'Report released to the referring clinician.', DATE '2026-10-08'),

    -- Karim Nabil (5): follow-up only, so the list shows mixed journey lengths
    (5, 'Dr. Sara Hassan',   'Scan Request',   'X-Ray', '',            'Annual chest review for occupational health.',                         DATE '2026-11-12'),
    (5, 'Dr. Sara Hassan',   'Report Ready',   'X-Ray', 'No active lung disease.',         'Report filed for occupational health.',          DATE '2026-11-17')
) AS seed(patient_id, doctor_name, stage, scan_type, outcome, notes, visit_date)
WHERE NOT EXISTS (SELECT 1 FROM radiology_workflows);

-- Phase 2 (Person 3): sample department files (scans, reports, referrals) backed
-- by tracked files in backend/App_Data/department-files/sample-* (served only via
-- authenticated /api/files/{fileId}/preview and /download endpoints).
INSERT INTO department_files
    (patient_id, workflow_id, category, original_name, file_path, content_type, file_size, uploaded_by_user_id, uploaded_at)
SELECT seed.patient_id,
       NULL::INT,
       seed.category,
       seed.original_name,
       seed.file_path,
       seed.content_type,
       seed.file_size,
       (SELECT user_id FROM users WHERE email = 'sara.hassan@radiology.local'),
       seed.uploaded_at
FROM (VALUES
    (1, 'Scan',     'chest-xray-pa-lateral.png', 'sample-scan-chest.png',   'image/png',       671, TIMESTAMPTZ '2026-06-05T10:30:00Z'),
    (1, 'Report',   'chest-xray-report.pdf',     'sample-report-chest.pdf', 'application/pdf', 627, TIMESTAMPTZ '2026-06-08T14:15:00Z'),
    (2, 'Referral', 'ct-abdomen-referral.pdf',   'sample-referral-ct.pdf',  'application/pdf', 632, TIMESTAMPTZ '2026-07-19T09:00:00Z'),
    (3, 'Scan',     'right-knee-mri-slice.png',  'sample-scan-knee.png',    'image/png',       967, TIMESTAMPTZ '2026-08-18T11:45:00Z')
) AS seed(patient_id, category, original_name, file_path, content_type, file_size, uploaded_at)
WHERE NOT EXISTS (SELECT 1 FROM department_files);
