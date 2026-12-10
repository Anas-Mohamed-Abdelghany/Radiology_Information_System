-- Radiology Information System - Phase 1 + Phase 2
-- Option A: plain SQL schema (no EF Core migrations). PostgreSQL.
-- Run FIRST on an empty database. Re-running it wipes and rebuilds all tables.
--
-- Matches the EF Core mapping in backend/Data/RadiologyDbContext.cs.
-- photo_path is NOT NULL: '' means "no photo uploaded yet" (never NULL).

-- Children first: radiology_workflows has a foreign key to patients and staff.
DROP TABLE IF EXISTS radiology_workflows;
DROP TABLE IF EXISTS patients;
DROP TABLE IF EXISTS staff;

CREATE TABLE staff (
    staff_id      SERIAL PRIMARY KEY,
    email         VARCHAR(255) NOT NULL UNIQUE,   -- login name (API contract uses email)
    password_hash VARCHAR(255) NOT NULL,          -- bcrypt hash, never the real password
    full_name     VARCHAR(120) NOT NULL,
    role          VARCHAR(30)  NOT NULL DEFAULT 'Staff',
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE TABLE patients (
    patient_id    SERIAL PRIMARY KEY,
    full_name     VARCHAR(120) NOT NULL,
    date_of_birth DATE         NOT NULL CHECK (date_of_birth < CURRENT_DATE),
    contact_info  VARCHAR(150) NOT NULL,
    photo_path    VARCHAR(500) NOT NULL DEFAULT '',
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_patients_full_name ON patients (full_name);

-- Phase 2 (Person 2): one step of one patient's radiology journey
-- ("Scan Request" -> "Scan Performed" -> "Report Ready" -> "Follow-up").
--
-- TODO (Person 3/4): there is no doctors table yet, so doctor_id stays NULL and
-- the denormalised doctor_name carries the display value; there is no users table
-- yet either, so created_by_user_id points at staff.staff_id (the only auth table).
CREATE TABLE radiology_workflows (
    workflow_id        SERIAL PRIMARY KEY,
    patient_id         INT NOT NULL REFERENCES patients(patient_id) ON DELETE CASCADE,
    doctor_id          INT NULL,                                   -- TODO (Person 3/4): FK doctors(doctor_id)
    doctor_name        VARCHAR(120) NOT NULL DEFAULT '',
    stage              VARCHAR(50) NOT NULL
                       CHECK (stage IN ('Scan Request', 'Scan Performed', 'Report Ready', 'Follow-up')),
    scan_type          VARCHAR(50) NOT NULL
                       CHECK (scan_type IN ('X-Ray', 'CT', 'MRI', 'Ultrasound', 'Other')),
    outcome            VARCHAR(200) NOT NULL DEFAULT '',
    notes              TEXT NOT NULL DEFAULT '',
    visit_date         DATE NOT NULL,
    created_by_user_id INT NULL REFERENCES staff(staff_id) ON DELETE SET NULL,  -- TODO (Person 3/4): users(user_id)
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- The profile page always reads one patient's journeys newest first.
CREATE INDEX idx_radiology_workflows_patient_visit
    ON radiology_workflows (patient_id, visit_date DESC);
