-- Radiology Information System - Phase 1
-- Option A: plain SQL schema (no EF Core migrations). PostgreSQL.
-- Run FIRST on an empty database. Re-running it wipes and rebuilds both tables.
--
-- Matches the EF Core mapping in backend/Data/RadiologyDbContext.cs.
-- photo_path is NOT NULL: '' means "no photo uploaded yet" (never NULL).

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
