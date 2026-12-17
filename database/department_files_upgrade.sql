-- Additive upgrade for existing databases. Run once after database/schema.sql.
-- Phase 2 (Person 3): adds the department_files table to a database that was
-- created before Person 3's changes, without touching existing tables.
-- Fresh databases get this table straight from database/schema.sql and do not
-- need this file.
CREATE TABLE IF NOT EXISTS department_files (
    file_id             SERIAL PRIMARY KEY,
    patient_id          INT NOT NULL REFERENCES patients(patient_id) ON DELETE CASCADE,
    workflow_id         INT NULL REFERENCES radiology_workflows(workflow_id) ON DELETE SET NULL,
    category            VARCHAR(30) NOT NULL
                        CHECK (category IN ('Scan', 'Report', 'Referral')),
    original_name       VARCHAR(255) NOT NULL,
    file_path           VARCHAR(500) NOT NULL,
    content_type        VARCHAR(100) NOT NULL DEFAULT '',
    file_size           BIGINT NOT NULL DEFAULT 0,
    uploaded_by_user_id INT NULL REFERENCES staff(staff_id) ON DELETE SET NULL,
    uploaded_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_department_files_patient_uploaded
    ON department_files (patient_id, uploaded_at DESC);

CREATE INDEX IF NOT EXISTS idx_department_files_workflow
    ON department_files (workflow_id)
    WHERE workflow_id IS NOT NULL;

CREATE INDEX IF NOT EXISTS idx_department_files_uploaded_by
    ON department_files (uploaded_by_user_id)
    WHERE uploaded_by_user_id IS NOT NULL;
