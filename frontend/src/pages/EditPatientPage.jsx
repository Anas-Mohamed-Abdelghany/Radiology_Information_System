import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import Navbar from "../components/Navbar";
import { getPatientById, updatePatient, getPhotoFullUrl } from "../api/patientApi";

const MAX_PHOTO_SIZE = 5 * 1024 * 1024;
const ACCEPTED_TYPES = ["image/jpeg", "image/png", "image/webp"];

export default function EditPatientPage({ onLogout, staff }) {
  const navigate = useNavigate();
  const { id } = useParams();

  const [form, setForm] = useState({ fullName: "", dateOfBirth: "", contactInfo: "" });
  const [currentPhoto, setCurrentPhoto] = useState("");
  const [newPhoto, setNewPhoto] = useState(null);
  const [preview, setPreview] = useState("");
  const [loading, setLoading] = useState(true);
  const [notFound, setNotFound] = useState(false);
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  // Pre-fill the form with the existing patient.
  useEffect(() => {
    let cancelled = false;

    async function load() {
      try {
        setLoading(true);
        setError("");
        setNotFound(false);
        const patient = await getPatientById(id);
        if (cancelled) return;
        setForm({
          fullName: patient.fullName,
          dateOfBirth: patient.dateOfBirth,
          contactInfo: patient.contactInfo,
        });
        setCurrentPhoto(patient.photoUrl || "");
      } catch (err) {
        if (cancelled) return;
        if (err.message === "UNAUTHORIZED") { navigate("/login", { replace: true }); return; }
        if (err.message === "NOT_FOUND") { setNotFound(true); return; }
        setError(err.message || "Could not load the patient.");
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();
    return () => { cancelled = true; };
  }, [id, navigate]);

  // Local preview for a newly chosen photo.
  useEffect(() => {
    if (!newPhoto) { setPreview(""); return undefined; }
    const url = URL.createObjectURL(newPhoto);
    setPreview(url);
    return () => URL.revokeObjectURL(url);
  }, [newPhoto]);

  function validate() {
    if (!form.fullName.trim() || form.fullName.trim().length > 120) return "Enter a name up to 120 characters.";
    if (!form.dateOfBirth || form.dateOfBirth >= new Date().toISOString().slice(0, 10)) return "Date of birth must be in the past.";
    if (!form.contactInfo.trim() || form.contactInfo.trim().length > 150) return "Enter contact information up to 150 characters.";
    if (newPhoto) {
      if (!ACCEPTED_TYPES.includes(newPhoto.type) || !/\.(jpe?g|png|webp)$/i.test(newPhoto.name)) return "Choose a JPG, PNG, or WEBP image.";
      if (newPhoto.size > MAX_PHOTO_SIZE) return "Photo must be 5 MB or smaller.";
    }
    return "";
  }

  async function handleSubmit(event) {
    event.preventDefault();
    const validationError = validate();
    if (validationError) { setError(validationError); return; }

    const body = new FormData();
    body.append("fullName", form.fullName.trim());
    body.append("dateOfBirth", form.dateOfBirth);
    body.append("contactInfo", form.contactInfo.trim());
    if (newPhoto) body.append("photo", newPhoto); // optional: omitted = keep the current photo

    try {
      setSubmitting(true);
      setError("");
      await updatePatient(id, body);
      navigate("/patients", { replace: true });
    } catch (err) {
      if (err.message === "UNAUTHORIZED") { navigate("/login", { replace: true }); return; }
      if (err.message === "NOT_FOUND") { setNotFound(true); return; }
      setError(err.message || "Could not update patient.");
    } finally {
      setSubmitting(false);
    }
  }

  const shownPhoto = preview || getPhotoFullUrl(currentPhoto);

  return (
    <div style={styles.container}>
      <Navbar title="Radiology / Edit patient" onLogout={onLogout} staff={staff} />
      <main style={styles.card}>
        <button type="button" style={styles.back} onClick={() => navigate("/patients")}>← Back to patients</button>
        <h1 style={styles.heading}>Edit patient #{id}</h1>

        {loading ? (
          <p style={styles.description}>Loading patient...</p>
        ) : notFound ? (
          <div role="alert" style={styles.error}>This patient no longer exists. It may have been deleted.</div>
        ) : (
          <>
            <p style={styles.description}>Update the details below. Choose a new photo only if you want to replace the current one.</p>
            {error && <div role="alert" style={styles.error}>{error}</div>}

            <form onSubmit={handleSubmit} noValidate>
              <fieldset disabled={submitting} style={{ border: 0, padding: 0, margin: 0 }}>
              <label style={styles.label} htmlFor="fullName">Full name</label>
              <input id="fullName" name="fullName" autoComplete="name" maxLength={120} required value={form.fullName} onChange={(event) => setForm({ ...form, fullName: event.target.value })} style={styles.input} />

              <label style={styles.label} htmlFor="dateOfBirth">Date of birth</label>
              <input id="dateOfBirth" name="dateOfBirth" type="date" max={new Date().toISOString().slice(0, 10)} required value={form.dateOfBirth} onChange={(event) => setForm({ ...form, dateOfBirth: event.target.value })} style={styles.input} />

              <label style={styles.label} htmlFor="contactInfo">Contact information</label>
              <input id="contactInfo" name="contactInfo" maxLength={150} autoComplete="tel" required value={form.contactInfo} onChange={(event) => setForm({ ...form, contactInfo: event.target.value })} style={styles.input} />

              <span style={styles.label}>{newPhoto ? "New photo (preview)" : "Current photo"}</span>
              {shownPhoto ? (
                <img src={shownPhoto} alt="Patient photo" style={styles.preview} />
              ) : (
                <div style={styles.noPhoto}>No photo</div>
              )}

              <label style={styles.label} htmlFor="photo">Replace photo (optional)</label>
              <input id="photo" name="photo" type="file" accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp" onChange={(event) => setNewPhoto(event.target.files?.[0] || null)} style={styles.file} />
              <span style={styles.hint}>JPG, PNG, or WEBP · up to 5 MB</span>

              <div style={styles.actions}>
                <button type="button" style={styles.cancel} disabled={submitting} onClick={() => navigate("/patients")}>Cancel</button>
                <button type="submit" style={styles.submit} disabled={submitting}>{submitting ? "Saving…" : "Save changes"}</button>
              </div>
              </fieldset>
            </form>
          </>
        )}
      </main>
    </div>
  );
}

const styles = {
  container: { minHeight: "100vh", background: "#f1f5f9", fontFamily: "sans-serif" },
  card: { boxSizing: "border-box", maxWidth: 620, margin: "28px auto", padding: 28, background: "#fff", borderRadius: 10, boxShadow: "0 1px 3px rgba(0,0,0,.08)" },
  back: { border: 0, padding: 0, background: "transparent", color: "#0f766e", cursor: "pointer", fontWeight: 600 },
  heading: { color: "#0f172a", fontSize: 24, margin: "20px 0 6px" },
  description: { color: "#64748b", margin: "0 0 22px" },
  label: { display: "block", margin: "16px 0 7px", color: "#334155", fontSize: 14, fontWeight: 600 },
  input: { boxSizing: "border-box", width: "100%", padding: "10px 12px", border: "1px solid #cbd5e1", borderRadius: 6, fontSize: 15 },
  file: { display: "block", width: "100%", padding: 10, border: "1px dashed #cbd5e1", borderRadius: 6, color: "#334155" },
  hint: { display: "block", marginTop: 6, fontSize: 12, color: "#64748b" },
  preview: { display: "block", width: 128, height: 128, borderRadius: 8, border: "1px solid #e2e8f0", objectFit: "cover" },
  noPhoto: { display: "flex", alignItems: "center", justifyContent: "center", width: 128, height: 128, borderRadius: 8, border: "1px dashed #cbd5e1", color: "#94a3b8", fontSize: 13 },
  error: { padding: 12, marginBottom: 14, borderRadius: 6, background: "#fef2f2", color: "#b91c1c", fontSize: 14 },
  actions: { display: "flex", justifyContent: "flex-end", gap: 10, marginTop: 24 },
  cancel: { padding: "10px 15px", border: "1px solid #cbd5e1", borderRadius: 6, background: "#fff", color: "#334155", cursor: "pointer" },
  submit: { padding: "10px 16px", border: 0, borderRadius: 6, background: "#0f766e", color: "#fff", fontWeight: 600, cursor: "pointer" },
};
