-- Additive upgrade for existing databases. Run once after database/schema.sql.
-- Phase 2 (Person 2): adds the radiology workflow table to a database that was
-- created before Phase 2, without touching patients, staff or the audit trail.
-- Fresh databases get this table straight from database/schema.sql and do not
-- need this file.
CREATE TABLE IF NOT EXISTS radiology_workflows (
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

CREATE INDEX IF NOT EXISTS idx_radiology_workflows_patient_visit
    ON radiology_workflows (patient_id, visit_date DESC);
