-- Radiology Information System - Phase 1 + Phase 2
-- Option A: plain SQL schema (no EF Core migrations). PostgreSQL.
-- Run FIRST on an empty database. Re-running it wipes and rebuilds all tables.
--
-- Matches the EF Core mapping in backend/Data/RadiologyDbContext.cs.
-- photo_path is NOT NULL: '' means "no photo uploaded yet" (never NULL).

-- Children first: dependent tables reference patients, workflows, and users.
DROP TABLE IF EXISTS department_files;
DROP TABLE IF EXISTS contact_inquiries;
DROP TABLE IF EXISTS radiology_workflows;
DROP TABLE IF EXISTS patient_audit_trail;
DROP TABLE IF EXISTS patients;
DROP TABLE IF EXISTS users;

CREATE TABLE users (
    user_id       SERIAL PRIMARY KEY,
    email         VARCHAR(255) NOT NULL UNIQUE,   -- login name (API contract uses email)
    password_hash VARCHAR(255) NOT NULL,          -- bcrypt hash, never the real password
    full_name     VARCHAR(120) NOT NULL,
    role          VARCHAR(30)  NOT NULL CHECK (role IN ('Patient', 'Doctor', 'Staff', 'Admin')),
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE TABLE patients (
    patient_id    SERIAL PRIMARY KEY,
    user_id       INT UNIQUE REFERENCES users(user_id) ON DELETE SET NULL,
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
-- yet either, so created_by_user_id points at users.user_id.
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
    created_by_user_id INT NULL REFERENCES users(user_id) ON DELETE SET NULL,
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- The profile page always reads one patient's journeys newest first.
CREATE INDEX idx_radiology_workflows_patient_visit
    ON radiology_workflows (patient_id, visit_date DESC);

-- Phase 2 (Person 3): department files (scans, reports, referrals) attached to a patient
-- and optionally to a specific radiology workflow stage.
CREATE TABLE department_files (
    file_id             SERIAL PRIMARY KEY,
    patient_id          INT NOT NULL REFERENCES patients(patient_id) ON DELETE CASCADE,
    workflow_id         INT NULL REFERENCES radiology_workflows(workflow_id) ON DELETE SET NULL,
    category            VARCHAR(30) NOT NULL
                        CHECK (category IN ('Scan', 'Report', 'Referral')),
    original_name       VARCHAR(255) NOT NULL,
    file_path           VARCHAR(500) NOT NULL,
    content_type        VARCHAR(100) NOT NULL DEFAULT '',
    file_size           BIGINT NOT NULL DEFAULT 0,
    uploaded_by_user_id INT NULL REFERENCES users(user_id) ON DELETE SET NULL,
    uploaded_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_department_files_patient_uploaded
    ON department_files (patient_id, uploaded_at DESC);

CREATE INDEX idx_department_files_workflow
    ON department_files (workflow_id)
    WHERE workflow_id IS NOT NULL;

CREATE INDEX idx_department_files_uploaded_by
    ON department_files (uploaded_by_user_id)
    WHERE uploaded_by_user_id IS NOT NULL;

CREATE TABLE patient_audit_trail (
    audit_id SERIAL PRIMARY KEY,
    patient_id INT NULL REFERENCES patients(patient_id) ON DELETE SET NULL,
    action VARCHAR(20) NOT NULL,
    staff_id INT NULL REFERENCES users(user_id) ON DELETE SET NULL,
    staff_name VARCHAR(120) NOT NULL,
    staff_email VARCHAR(255) NOT NULL,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE contact_inquiries (
    inquiry_id SERIAL PRIMARY KEY,
    full_name VARCHAR(120) NOT NULL,
    email VARCHAR(255) NOT NULL,
    phone VARCHAR(40) NOT NULL DEFAULT '',
    message TEXT NOT NULL,
    status VARCHAR(20) NOT NULL DEFAULT 'New' CHECK (status IN ('New', 'Reviewed')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
