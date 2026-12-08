-- Additive upgrade for existing databases. Run once after 01_schema.sql.
CREATE TABLE IF NOT EXISTS patient_audit_trail (
    audit_id BIGSERIAL PRIMARY KEY,
    patient_id INTEGER NOT NULL,
    action VARCHAR(20) NOT NULL,
    staff_id INTEGER NULL,
    staff_name VARCHAR(120) NOT NULL,
    staff_email VARCHAR(255) NOT NULL,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    details JSONB NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_patient_audit_patient_time
    ON patient_audit_trail (patient_id, occurred_at DESC);
