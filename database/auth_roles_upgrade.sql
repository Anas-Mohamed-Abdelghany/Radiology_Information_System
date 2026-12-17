-- Upgrade an existing Phase 1 database to the Person 1 account/contact schema.
-- Keeps existing users and patient/workflow/audit data. Safe to run more than once.

DO $$
BEGIN
    IF to_regclass('public.users') IS NULL AND to_regclass('public.staff') IS NOT NULL THEN
        ALTER TABLE staff RENAME TO users;
    END IF;
END $$;

DO $$
BEGIN
    IF to_regclass('public.users') IS NOT NULL
       AND EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='users' AND column_name='staff_id')
       AND NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema='public' AND table_name='users' AND column_name='user_id') THEN
        ALTER TABLE users RENAME COLUMN staff_id TO user_id;
    END IF;
END $$;

-- Map the old Phase 1 job titles to the four Phase 2 roles.
UPDATE users SET role = CASE role
    WHEN 'Radiologist' THEN 'Doctor'
    WHEN 'Technician' THEN 'Staff'
    WHEN 'Receptionist' THEN 'Staff'
    WHEN 'Patient' THEN 'Patient'
    WHEN 'Doctor' THEN 'Doctor'
    WHEN 'Admin' THEN 'Admin'
    WHEN 'Staff' THEN 'Staff'
    ELSE 'Staff'
END;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'users_role_allowed') THEN
        ALTER TABLE users ADD CONSTRAINT users_role_allowed
            CHECK (role IN ('Patient', 'Doctor', 'Staff', 'Admin'));
    END IF;
END $$;

ALTER TABLE patients ADD COLUMN IF NOT EXISTS user_id INT NULL;
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'patients_user_id_fkey') THEN
        ALTER TABLE patients ADD CONSTRAINT patients_user_id_fkey
            FOREIGN KEY (user_id) REFERENCES users(user_id) ON DELETE SET NULL;
    END IF;
END $$;
CREATE UNIQUE INDEX IF NOT EXISTS idx_patients_user_id_unique ON patients(user_id) WHERE user_id IS NOT NULL;

CREATE TABLE IF NOT EXISTS contact_inquiries (
    inquiry_id SERIAL PRIMARY KEY,
    full_name VARCHAR(120) NOT NULL,
    email VARCHAR(255) NOT NULL,
    phone VARCHAR(40) NOT NULL DEFAULT '',
    message TEXT NOT NULL,
    status VARCHAR(20) NOT NULL DEFAULT 'New' CHECK (status IN ('New', 'Reviewed')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- Link the existing demo patient account to its first patient row if this
-- upgrade is rerun after the updated seed data has created that account.
UPDATE patients p
SET user_id = u.user_id
FROM users u
WHERE u.email = 'patient@radiology.local'
  AND p.patient_id = (SELECT MIN(patient_id) FROM patients)
  AND p.user_id IS NULL;
