import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  deleteDepartmentFile,
  fetchDepartmentFileBlob,
  getPatientFiles,
  uploadPatientFile,
} from "../api/departmentFileApi";
import { getCurrentStaff } from "../api/authApi";

const CATEGORIES = ["Scan", "Report", "Referral"];
const ALLOWED_EXTENSIONS = [".pdf", ".jpg", ".jpeg", ".png", ".webp"];
const MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024; // 10 MB

// Explicit role allowlists matching backend DepartmentFilePolicies.
const UPLOAD_ROLES = new Set(["Admin", "Staff", "Doctor", "Radiologist", "Technician", "Receptionist"]);
const DELETE_ROLES = new Set(["Admin", "Staff", "Radiologist", "Technician", "Receptionist"]);

const CATEGORY_BADGE = {
  Scan: { background: "#dbeafe", color: "#1d4ed8" },
  Report: { background: "#dcfce7", color: "#15803d" },
  Referral: { background: "#fef3c7", color: "#b45309" },
};

export default function DepartmentFilesPanel({ patientId, workflows = [], onFilesChanged }) {
  const navigate = useNavigate();
  const fileInputRef = useRef(null);

  const [files, setFiles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [successMessage, setSuccessMessage] = useState("");

  const [canUpload, setCanUpload] = useState(false);
  const [canDelete, setCanDelete] = useState(false);

  const [category, setCategory] = useState(CATEGORIES[0]);
  const [workflowId, setWorkflowId] = useState("");
  const [selectedFile, setSelectedFile] = useState(null);
  const [uploading, setUploading] = useState(false);
  const [uploadError, setUploadError] = useState("");
  const [deletingId, setDeletingId] = useState(null);
  const [busyFileId, setBusyFileId] = useState(null);
  const [previewModal, setPreviewModal] = useState(null); // { file, objectUrl }

  const loadFiles = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const data = await getPatientFiles(patientId);
      setFiles(Array.isArray(data) ? data : []);
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setError("You are not allowed to view files for this patient.");
        return;
      }
      setError(err.message || "Could not load department files.");
    } finally {
      setLoading(false);
    }
  }, [patientId, navigate]);

  useEffect(() => {
    loadFiles();
  }, [loadFiles]);

  useEffect(() => {
    let cancelled = false;
    getCurrentStaff()
      .then((staff) => {
        if (cancelled || !staff) return;
        const role = (staff.role || "").trim();
        setCanUpload(UPLOAD_ROLES.has(role));
        setCanDelete(DELETE_ROLES.has(role));
      })
      .catch(() => {
        if (!cancelled) {
          setCanUpload(false);
          setCanDelete(false);
        }
      });
    return () => {
      cancelled = true;
    };
  }, []);

  // Revoke any active preview object URL on unmount or modal change.
  useEffect(() => {
    return () => {
      if (previewModal?.objectUrl) {
        URL.revokeObjectURL(previewModal.objectUrl);
      }
    };
  }, [previewModal]);

  function validateFile(file) {
    if (!file) return "Please select a file to upload.";
    if (file.size === 0) return "The selected file is empty.";
    if (file.size > MAX_FILE_SIZE_BYTES) return "File size must be 10 MB or smaller.";

    const lower = file.name.toLowerCase();
    const hasAllowedExt = ALLOWED_EXTENSIONS.some((ext) => lower.endsWith(ext));
    if (!hasAllowedExt) {
      return "Supported formats: PDF, JPG, JPEG, PNG, WEBP.";
    }
    return "";
  }

  async function handleUpload(event) {
    event.preventDefault();
    setSuccessMessage("");
    const validationError = validateFile(selectedFile);
    if (validationError) {
      setUploadError(validationError);
      return;
    }

    try {
      setUploading(true);
      setUploadError("");
      await uploadPatientFile(patientId, {
        category,
        workflowId: workflowId ? Number(workflowId) : null,
        file: selectedFile,
      });

      const uploadedName = selectedFile.name;
      setSelectedFile(null);
      if (fileInputRef.current) fileInputRef.current.value = "";
      setWorkflowId("");
      setSuccessMessage(`Uploaded "${uploadedName}" (${category}).`);
      await loadFiles();
      if (onFilesChanged) onFilesChanged();
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setUploadError("You are not allowed to upload department files.");
        return;
      }
      setUploadError(err.message || "Could not upload department file.");
    } finally {
      setUploading(false);
    }
  }

  async function handlePreview(file) {
    setError("");
    setSuccessMessage("");
    try {
      setBusyFileId(file.fileId);
      const blob = await fetchDepartmentFileBlob(file.fileId, "preview");
      const objectUrl = URL.createObjectURL(blob);
      setPreviewModal({ file, objectUrl });
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setError("You are not allowed to preview this file.");
        return;
      }
      if (err.message === "UNSUPPORTED_PREVIEW") {
        setError("This file format cannot be previewed inline. Use Download instead.");
        return;
      }
      if (err.message === "NOT_FOUND") {
        setError("This file no longer exists.");
        await loadFiles();
        return;
      }
      setError(err.message || "Could not preview department file.");
    } finally {
      setBusyFileId(null);
    }
  }

  async function handleDownload(file) {
    setError("");
    setSuccessMessage("");
    try {
      setBusyFileId(file.fileId);
      const blob = await fetchDepartmentFileBlob(file.fileId, "download");
      const objectUrl = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = objectUrl;
      link.download = file.originalName || "department-file";
      document.body.appendChild(link);
      link.click();
      link.remove();
      setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setError("You are not allowed to download this file.");
        return;
      }
      if (err.message === "NOT_FOUND") {
        setError("This file no longer exists.");
        await loadFiles();
        return;
      }
      setError(err.message || "Could not download department file.");
    } finally {
      setBusyFileId(null);
    }
  }

  async function handleDelete(file) {
    if (!window.confirm(`Delete "${file.originalName}"?`)) return;

    setSuccessMessage("");
    try {
      setDeletingId(file.fileId);
      setError("");
      await deleteDepartmentFile(file.fileId);
      setSuccessMessage(`Deleted "${file.originalName}".`);
      await loadFiles();
      if (onFilesChanged) onFilesChanged();
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login", { replace: true });
        return;
      }
      if (err.message === "FORBIDDEN") {
        setError("Only authorized staff or administrators can delete department files.");
        return;
      }
      setError(err.message || "Could not delete department file.");
    } finally {
      setDeletingId(null);
    }
  }

  const workflowLabelById = new Map(
    workflows.map((wf) => [wf.workflowId, `${wf.visitDate} · ${wf.stage} (${wf.scanType})`])
  );

  return (
    <section style={styles.section}>
      <div style={styles.header}>
        <h2 style={styles.title}>Department Files (Scans, Reports & Referrals)</h2>
        <span style={styles.countBadge}>
          {files.length} file{files.length === 1 ? "" : "s"}
        </span>
      </div>

      {canUpload && (
        <form onSubmit={handleUpload} style={styles.uploadBox} noValidate>
          <div style={styles.formRow}>
            <div style={styles.field}>
              <label style={styles.label} htmlFor="dept-file-category">
                Category
              </label>
              <select
                id="dept-file-category"
                value={category}
                onChange={(e) => setCategory(e.target.value)}
                disabled={uploading}
                style={styles.input}
              >
                {CATEGORIES.map((cat) => (
                  <option key={cat} value={cat}>
                    {cat}
                  </option>
                ))}
              </select>
            </div>

            {workflows.length > 0 && (
              <div style={styles.field}>
                <label style={styles.label} htmlFor="dept-file-workflow">
                  Workflow stage (optional)
                </label>
                <select
                  id="dept-file-workflow"
                  value={workflowId}
                  onChange={(e) => setWorkflowId(e.target.value)}
                  disabled={uploading}
                  style={styles.input}
                >
                  <option value="">— General patient file —</option>
                  {workflows.map((wf) => (
                    <option key={wf.workflowId} value={wf.workflowId}>
                      {wf.visitDate} · {wf.stage} ({wf.scanType})
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div style={{ ...styles.field, flex: "2 1 220px" }}>
              <label style={styles.label} htmlFor="dept-file-input">
                File (PDF, JPG, PNG, WEBP · max 10 MB)
              </label>
              <input
                ref={fileInputRef}
                id="dept-file-input"
                type="file"
                accept=".pdf,.jpg,.jpeg,.png,.webp"
                disabled={uploading}
                onChange={(e) => {
                  setUploadError("");
                  setSelectedFile(e.target.files?.[0] || null);
                }}
                style={styles.fileInput}
              />
            </div>

            <div style={styles.uploadAction}>
              <button type="submit" disabled={uploading} style={styles.uploadBtn}>
                {uploading ? "Uploading…" : "+ Upload file"}
              </button>
            </div>
          </div>

          {uploadError && (
            <p role="alert" style={styles.errorText}>
              {uploadError}
            </p>
          )}
        </form>
      )}

      {successMessage && (
        <div role="status" style={styles.successBanner}>
          {successMessage}
        </div>
      )}

      {error && (
        <div role="alert" style={styles.errorBanner}>
          {error}
        </div>
      )}

      {loading ? (
        <p style={styles.muted}>Loading department files...</p>
      ) : files.length === 0 ? (
        <p style={styles.muted}>No scans, reports, or referrals uploaded yet.</p>
      ) : (
        <ul style={styles.list}>
          {files.map((file) => {
            const isPdf = file.contentType === "application/pdf";
            const badgeStyle = CATEGORY_BADGE[file.category] || CATEGORY_BADGE.Scan;
            const isBusy = busyFileId === file.fileId || deletingId === file.fileId;
            const linkedWorkflowLabel = file.workflowId ? workflowLabelById.get(file.workflowId) : null;

            return (
              <li key={file.fileId} style={styles.item}>
                <div style={styles.itemLeft}>
                  <div style={isPdf ? styles.pdfIcon : styles.imgIcon}>{isPdf ? "PDF" : "IMG"}</div>

                  <div style={styles.itemInfo}>
                    <div style={styles.itemTop}>
                      <span style={{ ...styles.badge, ...badgeStyle }}>{file.category}</span>
                      <button
                        type="button"
                        onClick={() => handlePreview(file)}
                        disabled={isBusy}
                        style={styles.fileNameBtn}
                      >
                        {file.originalName}
                      </button>
                    </div>
                    <p style={styles.meta}>
                      {formatBytes(file.fileSize)} · Uploaded {formatDate(file.uploadedAt)}
                      {linkedWorkflowLabel ? ` · Stage: ${linkedWorkflowLabel}` : ""}
                    </p>
                  </div>
                </div>

                <div style={styles.itemActions}>
                  <button
                    type="button"
                    disabled={isBusy}
                    onClick={() => handlePreview(file)}
                    style={styles.previewBtn}
                  >
                    {busyFileId === file.fileId ? "Loading…" : "Preview"}
                  </button>
                  <button
                    type="button"
                    disabled={isBusy}
                    onClick={() => handleDownload(file)}
                    style={styles.downloadBtn}
                  >
                    Download
                  </button>
                  {canDelete && (
                    <button
                      type="button"
                      disabled={isBusy}
                      onClick={() => handleDelete(file)}
                      style={styles.deleteBtn}
                    >
                      {deletingId === file.fileId ? "Deleting…" : "Delete"}
                    </button>
                  )}
                </div>
              </li>
            );
          })}
        </ul>
      )}

      {previewModal && (
        <div style={styles.overlay} onClick={() => setPreviewModal(null)}>
          <div
            role="dialog"
            aria-modal="true"
            aria-label={`Preview ${previewModal.file.originalName}`}
            style={styles.previewDialog}
            onClick={(e) => e.stopPropagation()}
          >
            <div style={styles.previewHeader}>
              <strong style={styles.previewTitle}>{previewModal.file.originalName}</strong>
              <button
                type="button"
                onClick={() => setPreviewModal(null)}
                style={styles.closeBtn}
              >
                Close
              </button>
            </div>
            <div style={styles.previewBody}>
              {previewModal.file.contentType === "application/pdf" ? (
                <iframe
                  title={previewModal.file.originalName}
                  src={previewModal.objectUrl}
                  style={styles.previewFrame}
                />
              ) : (
                <img
                  src={previewModal.objectUrl}
                  alt={previewModal.file.originalName}
                  style={styles.previewImage}
                />
              )}
            </div>
          </div>
        </div>
      )}
    </section>
  );
}

function formatBytes(bytes) {
  if (!bytes || bytes < 1024) return `${bytes || 0} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

function formatDate(isoString) {
  if (!isoString) return "";
  return isoString.slice(0, 10);
}

const styles = {
  section: { marginTop: 28, paddingTop: 20, borderTop: "1px solid #e2e8f0" },
  header: { display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12, marginBottom: 14 },
  title: { margin: 0, fontSize: 18, color: "#0f172a" },
  countBadge: {
    padding: "3px 10px",
    borderRadius: 999,
    background: "#f1f5f9",
    color: "#475569",
    fontSize: 12,
    fontWeight: 600,
  },
  uploadBox: {
    padding: 16,
    marginBottom: 16,
    border: "1px solid #e2e8f0",
    borderRadius: 8,
    background: "#f8fafc",
  },
  formRow: { display: "flex", flexWrap: "wrap", gap: 12, alignItems: "flex-end" },
  field: { flex: "1 1 160px", display: "flex", flexDirection: "column", gap: 4 },
  label: { fontSize: 12, fontWeight: 600, color: "#334155" },
  input: {
    padding: "8px 10px",
    border: "1px solid #cbd5e1",
    borderRadius: 6,
    fontSize: 14,
    background: "#ffffff",
  },
  fileInput: { fontSize: 13, padding: "5px 0" },
  uploadAction: { display: "flex", alignItems: "flex-end" },
  uploadBtn: {
    padding: "9px 14px",
    border: 0,
    borderRadius: 6,
    background: "#2563eb",
    color: "#ffffff",
    fontWeight: 600,
    cursor: "pointer",
    whiteSpace: "nowrap",
  },
  errorText: { margin: "10px 0 0", fontSize: 13, color: "#b91c1c" },
  successBanner: {
    padding: 10,
    marginBottom: 12,
    borderRadius: 6,
    background: "#f0fdf4",
    color: "#166534",
    fontSize: 13,
    border: "1px solid #bbf7d0",
  },
  errorBanner: {
    padding: 10,
    marginBottom: 12,
    borderRadius: 6,
    background: "#fef2f2",
    color: "#b91c1c",
    fontSize: 13,
    border: "1px solid #fecaca",
  },
  muted: { color: "#64748b", fontSize: 14, margin: "10px 0" },
  list: { listStyle: "none", padding: 0, margin: 0, display: "flex", flexDirection: "column", gap: 10 },
  item: {
    display: "flex",
    flexWrap: "wrap",
    alignItems: "center",
    justifyContent: "space-between",
    gap: 12,
    padding: 12,
    border: "1px solid #e2e8f0",
    borderRadius: 8,
    background: "#ffffff",
  },
  itemLeft: { display: "flex", alignItems: "center", gap: 12, minWidth: 0, flex: "1 1 280px" },
  imgIcon: {
    width: 44,
    height: 44,
    borderRadius: 6,
    background: "#dbeafe",
    color: "#1d4ed8",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    fontSize: 12,
    fontWeight: 700,
    flexShrink: 0,
  },
  pdfIcon: {
    width: 44,
    height: 44,
    borderRadius: 6,
    background: "#fee2e2",
    color: "#b91c1c",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    fontSize: 12,
    fontWeight: 700,
    flexShrink: 0,
  },
  itemInfo: { minWidth: 0 },
  itemTop: { display: "flex", alignItems: "center", gap: 8, flexWrap: "wrap" },
  badge: { padding: "2px 8px", borderRadius: 999, fontSize: 12, fontWeight: 700 },
  fileNameBtn: {
    border: 0,
    padding: 0,
    background: "transparent",
    color: "#0f172a",
    fontWeight: 600,
    fontSize: 14,
    cursor: "pointer",
    textAlign: "left",
    wordBreak: "break-word",
  },
  meta: { margin: "4px 0 0", fontSize: 12, color: "#64748b" },
  itemActions: { display: "flex", alignItems: "center", gap: 8, flexShrink: 0 },
  previewBtn: {
    padding: "6px 10px",
    borderRadius: 6,
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    color: "#334155",
    fontSize: 13,
    fontWeight: 600,
    cursor: "pointer",
  },
  downloadBtn: {
    padding: "6px 10px",
    borderRadius: 6,
    border: "1px solid #cbd5e1",
    background: "#f8fafc",
    color: "#0f172a",
    fontSize: 13,
    fontWeight: 600,
    cursor: "pointer",
  },
  deleteBtn: {
    padding: "6px 10px",
    borderRadius: 6,
    border: "1px solid #fecaca",
    background: "#fef2f2",
    color: "#b91c1c",
    fontSize: 13,
    fontWeight: 600,
    cursor: "pointer",
  },
  overlay: {
    position: "fixed",
    inset: 0,
    background: "rgba(15, 23, 42, 0.55)",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    padding: 20,
    zIndex: 1000,
  },
  previewDialog: {
    width: "min(900px, 100%)",
    maxHeight: "90vh",
    background: "#ffffff",
    borderRadius: 10,
    display: "flex",
    flexDirection: "column",
    overflow: "hidden",
    boxShadow: "0 10px 30px rgba(0, 0, 0, 0.25)",
  },
  previewHeader: {
    display: "flex",
    alignItems: "center",
    justifyContent: "space-between",
    gap: 12,
    padding: "12px 16px",
    borderBottom: "1px solid #e2e8f0",
  },
  previewTitle: { fontSize: 14, color: "#0f172a", wordBreak: "break-word" },
  closeBtn: {
    padding: "6px 12px",
    borderRadius: 6,
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    color: "#334155",
    fontWeight: 600,
    cursor: "pointer",
  },
  previewBody: {
    padding: 16,
    overflow: "auto",
    display: "flex",
    justifyContent: "center",
    background: "#f8fafc",
  },
  previewFrame: { width: "100%", height: "72vh", border: 0, background: "#ffffff" },
  previewImage: { maxWidth: "100%", maxHeight: "72vh", objectFit: "contain", borderRadius: 6 },
};
