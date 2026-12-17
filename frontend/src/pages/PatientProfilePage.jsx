import { useCallback, useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import Navbar from "../components/Navbar";
import DepartmentFilesPanel from "../components/DepartmentFilesPanel";
import { getPatientProfile, getPhotoFullUrl } from "../api/patientApi";
import { addWorkflow, updateWorkflow } from "../api/workflowApi";
import { getCurrentStaff } from "../api/authApi";

// Phase 2 (Person 2 & Person 3): patient card, radiology workflow timeline, and department files.
// TODO (Person 4): render <BookAppointmentModal patientId={id} /> in this page once
//                   frontend/src/components/BookAppointmentModal.jsx exists.

const STAGES = ["Scan Request", "Scan Performed", "Report Ready", "Follow-up"];
const SCAN_TYPES = ["X-Ray", "CT", "MRI", "Ultrasound", "Other"];

const STAGE_BADGE = {
  "Scan Request": { background: "#e2e8f0", color: "#334155" },
  "Scan Performed": { background: "#dbeafe", color: "#1d4ed8" },
  "Report Ready": { background: "#dcfce7", color: "#15803d" },
  "Follow-up": { background: "#f3e8ff", color: "#7e22ce" },
};

const EMPTY_FORM = {
  stage: STAGES[0],
  scanType: SCAN_TYPES[0],
  visitDate: "",
  doctorName: "",
  outcome: "",
  notes: "",
};

export default function PatientProfilePage({ onLogout, staff }) {
  const navigate = useNavigate();
  const { id } = useParams();

  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState("");
  const [notFound, setNotFound] = useState(false);
  const [forbidden, setForbidden] = useState(false);

  // Only staff/doctor/admin sessions may add or edit stages; the API enforces this too.
  const [canEdit, setCanEdit] = useState(false);

  // Modal state: null (closed) or { mode: "add" } / { mode: "edit", workflow }.
  const [modal, setModal] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [saving, setSaving] = useState(false);
  const [modalError, setModalError] = useState("");

  const loadProfile = useCallback(
    async (silent = false) => {
      if (!silent) setLoading(true);
      setPageError("");
      setNotFound(false);
      setForbidden(false);
      try {
        const data = await getPatientProfile(id);
        setProfile(data);
      } catch (err) {
        if (err.message === "UNAUTHORIZED") {
          navigate("/login", { replace: true });
          return;
        }
        if (err.message === "FORBIDDEN") {
          setForbidden(true);
          setProfile(null);
          return;
        }
        if (err.message === "NOT_FOUND") {
          setNotFound(true);
          setProfile(null);
          return;
        }
        setPageError(err.message || "Could not load the patient profile.");
      } finally {
        if (!silent) setLoading(false);
      }
    },
    [id, navigate]
  );

  useEffect(() => {
    loadProfile();
  }, [loadProfile]);

  // Who is looking? A patient-session never sees the add/edit controls.
  useEffect(() => {
    let cancelled = false;
    getCurrentStaff()
      .then((staff) => {
        if (!cancelled) setCanEdit(Boolean(staff) && staff.role !== "Patient");
      })
      .catch(() => {
        if (!cancelled) setCanEdit(false);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  function openAdd() {
    setForm({ ...EMPTY_FORM, visitDate: new Date().toISOString().slice(0, 10) });
    setModalError("");
    setModal({ mode: "add" });
  }

  function openEdit(workflow) {
    setForm({
      stage: workflow.stage,
      scanType: workflow.scanType,
      visitDate: workflow.visitDate,
      doctorName: workflow.doctorName || "",
      outcome: workflow.outcome || "",
      notes: workflow.notes || "",
    });
    setModalError("");
    setModal({ mode: "edit", workflow });
  }

  function closeModal() {
    if (saving) return;
    setModal(null);
    setModalError("");
  }

  // Same rules as WorkflowValidator on the server, so the user sees them at once.
  function validateForm() {
    if (!STAGES.includes(form.stage)) return "Choose a valid stage.";
    if (!SCAN_TYPES.includes(form.scanType)) return "Choose a valid scan type.";
    if (!form.visitDate) return "Visit date is required.";
    if (form.doctorName.trim().length > 120) return "Doctor name must be 120 characters or fewer.";
    if (form.outcome.trim().length > 200) return "Outcome must be 200 characters or fewer.";
    if (form.notes.trim().length > 2000) return "Notes must be 2000 characters or fewer.";
    return "";
  }

  async function handleSubmit(event) {
    event.preventDefault();
    if (!modal) return;

    const clientError = validateForm();
    if (clientError) {
      setModalError(clientError);
      return;
    }

    const payload = {
      doctorId: modal.mode === "edit" ? modal.workflow.doctorId ?? null : null,
      doctorName: form.doctorName.trim(),
      stage: form.stage,
      scanType: form.scanType,
      outcome: form.outcome.trim(),
      notes: form.notes.trim(),
      visitDate: form.visitDate,
    };

    try {
      setSaving(true);
      setModalError("");
      if (modal.mode === "add") await addWorkflow(id, payload);
      else await updateWorkflow(modal.workflow.workflowId, payload);
      setModal(null);
      // Refresh the timeline right away so the new stage shows up immediately.
      await loadProfile(true);
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setModalError("You are not allowed to change radiology workflows.");
        return;
      }
      if (err.message === "NOT_FOUND") {
        setModalError("This record no longer exists. It may have been deleted.");
        await loadProfile(true);
        return;
      }
      setModalError(err.message || "Could not save the radiology stage.");
    } finally {
      setSaving(false);
    }
  }

  // Newest first: workflow rows come sorted from the API, other timeline entries
  // (appointments, files) are merged in and the whole list is re-sorted by date.
  const activities = buildActivities(profile);

  return (
    <div style={styles.container}>
      <Navbar title="Radiology / Patient profile" onLogout={onLogout} staff={staff} />

      <main style={styles.main}>
        <button type="button" style={styles.back} onClick={() => navigate("/patients")}>
          ← Back to patients
        </button>

        {loading ? (
          <p style={styles.description}>Loading patient profile...</p>
        ) : forbidden ? (
          <div role="alert" style={styles.error}>
            You are not allowed to open this patient profile.
          </div>
        ) : notFound ? (
          <div role="alert" style={styles.error}>
            This patient no longer exists. It may have been deleted.
          </div>
        ) : !profile ? (
          <div role="alert" style={styles.error}>
            {pageError || "Could not load the patient profile."}
          </div>
        ) : (
          <>
            {pageError && (
              <div role="alert" style={styles.error}>
                {pageError}
              </div>
            )}

            {/* ---------- Header card ---------- */}
            <section style={styles.headerCard}>
              {profile.patient.photoUrl ? (
                <img
                  src={getPhotoFullUrl(profile.patient.photoUrl)}
                  alt={profile.patient.fullName}
                  style={styles.photo}
                />
              ) : (
                <div style={styles.noPhoto}>No photo</div>
              )}

              <div style={styles.headerInfo}>
                <h1 style={styles.fullName}>{profile.patient.fullName}</h1>
                <p style={styles.metaLine}>
                  <span style={styles.metaLabel}>Patient #{profile.patient.patientId}</span>
                </p>
                <p style={styles.metaLine}>
                  <span style={styles.metaLabel}>Date of birth:</span> {profile.patient.dateOfBirth}
                </p>
                <p style={styles.metaLine}>
                  <span style={styles.metaLabel}>Contact info:</span> {profile.patient.contactInfo}
                </p>
              </div>

              <button
                type="button"
                style={styles.editPatientBtn}
                onClick={() => navigate(`/patients/${id}/edit`)}
              >
                Edit
              </button>
            </section>

            {/* ---------- Activity / radiology workflow timeline ---------- */}
            <section style={styles.timelineSection}>
              <div style={styles.timelineHeader}>
                <h2 style={styles.sectionTitle}>Activity / Radiology Workflow</h2>
                {canEdit && (
                  <button type="button" style={styles.addBtn} onClick={openAdd}>
                    + Add radiology stage
                  </button>
                )}
              </div>

              {activities.length === 0 ? (
                <p style={styles.description}>No radiology activity recorded yet.</p>
              ) : (
                <ol style={styles.timeline}>
                  {activities.map((item) => (
                    <li key={item.key} style={styles.timelineItem}>
                      <div style={styles.timelineDate}>{item.date}</div>
                      <div style={styles.timelineBody}>
                        <div style={styles.timelineTopRow}>
                          <span
                            style={{
                              ...styles.badge,
                              ...(STAGE_BADGE[item.title] || STAGE_BADGE["Scan Request"]),
                            }}
                          >
                            {item.title}
                          </span>
                          {item.subtitle && <span style={styles.scanType}>{item.subtitle}</span>}
                          {item.itemType === "Workflow" && canEdit && (
                            <button
                              type="button"
                              style={styles.editWorkflowBtn}
                              onClick={() => openEdit(item.workflow)}
                            >
                              Edit
                            </button>
                          )}
                        </div>
                        {item.details && <p style={styles.details}>{item.details}</p>}
                        {item.itemType !== "Workflow" && (
                          <p style={styles.itemTypeNote}>{item.itemType}</p>
                        )}
                      </div>
                    </li>
                  ))}
                </ol>
              )}
            </section>

            <DepartmentFilesPanel
              patientId={id}
              workflows={profile.workflows}
              onFilesChanged={() => loadProfile(true)}
            />
            {/* TODO (Person 4): <BookAppointmentModal patientId={id} /> goes here. */}
          </>
        )}
      </main>

      {modal && (
        <WorkflowModal
          mode={modal.mode}
          form={form}
          setForm={setForm}
          saving={saving}
          error={modalError}
          onSubmit={handleSubmit}
          onCancel={closeModal}
        />
      )}
    </div>
  );
}

// One modal for both actions: add a new stage, or edit an existing one's
// stage / outcome / notes (every field is pre-filled on edit).
function WorkflowModal({ mode, form, setForm, saving, error, onSubmit, onCancel }) {
  useEffect(() => {
    function onKeyDown(event) {
      if (event.key === "Escape" && !saving) onCancel();
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [saving, onCancel]);

  const update = (field) => (event) => setForm({ ...form, [field]: event.target.value });

  return (
    <div style={styles.overlay} onClick={() => !saving && onCancel()}>
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="workflow-modal-title"
        style={styles.dialog}
        onClick={(event) => event.stopPropagation()}
      >
        <h2 id="workflow-modal-title" style={styles.dialogTitle}>
          {mode === "add" ? "Add radiology stage" : "Edit radiology stage"}
        </h2>

        {error && (
          <p role="alert" style={styles.modalError}>
            {error}
          </p>
        )}

        <form onSubmit={onSubmit} noValidate>
          <fieldset disabled={saving} style={styles.fieldset}>
            <label style={styles.label} htmlFor="wf-stage">
              Stage
            </label>
            <select id="wf-stage" value={form.stage} onChange={update("stage")} style={styles.input}>
              {STAGES.map((stage) => (
                <option key={stage} value={stage}>
                  {stage}
                </option>
              ))}
            </select>

            <label style={styles.label} htmlFor="wf-scan-type">
              Scan type
            </label>
            <select
              id="wf-scan-type"
              value={form.scanType}
              onChange={update("scanType")}
              style={styles.input}
            >
              {SCAN_TYPES.map((scanType) => (
                <option key={scanType} value={scanType}>
                  {scanType}
                </option>
              ))}
            </select>

            <label style={styles.label} htmlFor="wf-visit-date">
              Visit date
            </label>
            <input
              id="wf-visit-date"
              type="date"
              required
              value={form.visitDate}
              onChange={update("visitDate")}
              style={styles.input}
            />

            <label style={styles.label} htmlFor="wf-doctor">
              Doctor name
            </label>
            <input
              id="wf-doctor"
              type="text"
              maxLength={120}
              placeholder="e.g. Dr. Sara Hassan"
              value={form.doctorName}
              onChange={update("doctorName")}
              style={styles.input}
            />

            <label style={styles.label} htmlFor="wf-outcome">
              Outcome
            </label>
            <input
              id="wf-outcome"
              type="text"
              maxLength={200}
              placeholder="e.g. No acute infiltrate."
              value={form.outcome}
              onChange={update("outcome")}
              style={styles.input}
            />

            <label style={styles.label} htmlFor="wf-notes">
              Notes
            </label>
            <textarea
              id="wf-notes"
              rows={3}
              maxLength={2000}
              placeholder="Anything the next reader should know."
              value={form.notes}
              onChange={update("notes")}
              style={{ ...styles.input, resize: "vertical" }}
            />

            <div style={styles.dialogActions}>
              <button type="button" onClick={onCancel} disabled={saving} style={styles.cancelBtn}>
                Cancel
              </button>
              <button type="submit" disabled={saving} style={styles.saveBtn}>
                {saving ? "Saving…" : mode === "add" ? "Add stage" : "Save changes"}
              </button>
            </div>
          </fieldset>
        </form>
      </div>
    </div>
  );
}

// Merge workflow rows with any other timeline entries (appointments/files once
// Person 3 / Person 4 add them) and sort newest date first.
function buildActivities(profile) {
  if (!profile) return [];

  const workflowItems = (profile.workflows || []).map((workflow) => ({
    key: `workflow-${workflow.workflowId}`,
    itemType: "Workflow",
    date: workflow.visitDate,
    title: workflow.stage,
    subtitle: workflow.scanType,
    details: [workflow.doctorName, workflow.outcome, workflow.notes]
      .filter((part) => part && part.trim())
      .join(" · "),
    workflow,
  }));

  const otherItems = (profile.timeline || [])
    .filter((item) => item.itemType !== "Workflow")
    .map((item) => ({
      key: `${item.itemType}-${item.referenceId}`,
      itemType: item.itemType,
      date: item.date,
      title: item.title,
      subtitle: item.subtitle,
      details: item.details,
      workflow: null,
    }));

  return [...workflowItems, ...otherItems].sort((a, b) => {
    if (a.date === b.date) return 0;
    return a.date < b.date ? 1 : -1;
  });
}

const styles = {
  container: { minHeight: "100vh", background: "#f1f5f9", fontFamily: "sans-serif" },
  main: {
    maxWidth: "960px",
    margin: "24px auto",
    background: "#ffffff",
    padding: "24px",
    borderRadius: "10px",
    boxShadow: "0 1px 3px rgba(0,0,0,0.08)",
    boxSizing: "border-box",
  },
  back: { border: 0, padding: 0, background: "transparent", color: "#0f766e", cursor: "pointer", fontWeight: 600 },
  description: { color: "#64748b", margin: "16px 0" },
  error: {
    padding: 12,
    margin: "16px 0",
    borderRadius: 6,
    background: "#fef2f2",
    color: "#b91c1c",
    fontSize: 14,
    border: "1px solid #fecaca",
  },

  // Header card
  headerCard: {
    display: "flex",
    alignItems: "flex-start",
    gap: 20,
    marginTop: 16,
    padding: 20,
    border: "1px solid #e2e8f0",
    borderRadius: 10,
    background: "#f8fafc",
  },
  photo: {
    width: 96,
    height: 96,
    borderRadius: 8,
    objectFit: "cover",
    border: "1px solid #cbd5e1",
    flexShrink: 0,
  },
  noPhoto: {
    width: 96,
    height: 96,
    borderRadius: 8,
    border: "1px dashed #cbd5e1",
    color: "#94a3b8",
    fontSize: 12,
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    textAlign: "center",
    flexShrink: 0,
  },
  headerInfo: { flex: 1, minWidth: 0 },
  fullName: { margin: "0 0 8px", fontSize: 24, color: "#0f172a" },
  metaLine: { margin: "4px 0", fontSize: 14, color: "#334155" },
  metaLabel: { color: "#64748b" },
  editPatientBtn: {
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    color: "#0f766e",
    padding: "8px 16px",
    borderRadius: 6,
    cursor: "pointer",
    fontWeight: 600,
    flexShrink: 0,
  },

  // Timeline
  timelineSection: { marginTop: 28 },
  timelineHeader: {
    display: "flex",
    justifyContent: "space-between",
    alignItems: "center",
    gap: 12,
    marginBottom: 12,
  },
  sectionTitle: { margin: 0, fontSize: 18, color: "#0f172a" },
  addBtn: {
    background: "#0f766e",
    color: "#ffffff",
    border: "none",
    padding: "9px 14px",
    borderRadius: 6,
    cursor: "pointer",
    fontWeight: 600,
  },
  timeline: { listStyle: "none", margin: 0, padding: 0 },
  timelineItem: {
    display: "flex",
    gap: 16,
    padding: "14px 0",
    borderBottom: "1px solid #f1f5f9",
  },
  timelineDate: { width: 96, flexShrink: 0, color: "#64748b", fontSize: 13, paddingTop: 2 },
  timelineBody: { flex: 1, minWidth: 0 },
  timelineTopRow: { display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap" },
  badge: {
    display: "inline-block",
    padding: "3px 10px",
    borderRadius: 999,
    fontSize: 12,
    fontWeight: 600,
  },
  scanType: { color: "#475569", fontSize: 13, fontWeight: 600 },
  editWorkflowBtn: {
    marginLeft: "auto",
    background: "transparent",
    border: "none",
    color: "#0f766e",
    cursor: "pointer",
    fontWeight: 600,
    fontSize: 13,
  },
  details: { margin: "6px 0 0", fontSize: 14, color: "#334155", lineHeight: 1.5 },
  itemTypeNote: { margin: "6px 0 0", fontSize: 12, color: "#94a3b8" },

  // Modal
  overlay: {
    position: "fixed",
    inset: 0,
    background: "rgba(15, 23, 42, 0.55)",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    zIndex: 1000,
    padding: 16,
  },
  dialog: {
    background: "#ffffff",
    borderRadius: 10,
    padding: 24,
    width: "100%",
    maxWidth: "480px",
    maxHeight: "90vh",
    overflowY: "auto",
    boxShadow: "0 10px 30px rgba(0,0,0,0.25)",
  },
  dialogTitle: { margin: "0 0 12px", fontSize: 20, color: "#0f172a" },
  fieldset: { border: 0, padding: 0, margin: 0 },
  label: { display: "block", margin: "14px 0 6px", color: "#334155", fontSize: 14, fontWeight: 600 },
  input: {
    boxSizing: "border-box",
    width: "100%",
    padding: "9px 12px",
    border: "1px solid #cbd5e1",
    borderRadius: 6,
    fontSize: 15,
    fontFamily: "inherit",
    background: "#ffffff",
    color: "#1e293b",
  },
  modalError: { color: "#dc2626", fontSize: 14, margin: "0 0 12px" },
  dialogActions: { display: "flex", justifyContent: "flex-end", gap: 10, marginTop: 22 },
  cancelBtn: {
    padding: "9px 16px",
    borderRadius: 6,
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    cursor: "pointer",
    color: "#334155",
  },
  saveBtn: {
    padding: "9px 16px",
    borderRadius: 6,
    border: "none",
    background: "#0f766e",
    color: "#ffffff",
    fontWeight: 600,
    cursor: "pointer",
  },
};
