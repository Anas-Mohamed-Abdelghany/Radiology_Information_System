import { useEffect } from "react";

export default function DeleteConfirmModal({
  isOpen,
  patientName,
  patientId,
  busy = false,
  error = "",
  onConfirm,
  onCancel,
}) {
  useEffect(() => {
    if (!isOpen) return;
    const onKeyDown = (e) => {
      if (e.key === "Escape" && !busy) onCancel();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [isOpen, busy, onCancel]);

  if (!isOpen) return null;

  return (
    <div style={styles.overlay} onClick={() => !busy && onCancel()}>
      <div
        style={styles.dialog}
        role="dialog"
        aria-modal="true"
        aria-labelledby="delete-title"
        onClick={(e) => e.stopPropagation()}
      >
        <h2 id="delete-title" style={styles.title}>Delete patient?</h2>
        <p style={styles.text}>
          You are about to permanently delete <strong>{patientName}</strong> (ID {patientId}).
          The record and the photo will be removed. This cannot be undone.
        </p>

        {error && <p style={styles.error}>{error}</p>}

        <div style={styles.actions}>
          <button type="button" onClick={onCancel} disabled={busy} style={styles.cancelBtn}>
            Cancel
          </button>
          <button type="button" onClick={onConfirm} disabled={busy} style={styles.deleteBtn}>
            {busy ? "Deleting..." : "Delete"}
          </button>
        </div>
      </div>
    </div>
  );
}

const styles = {
  overlay: {
    position: "fixed",
    inset: 0,
    background: "rgba(15, 23, 42, 0.55)",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    zIndex: 1000,
  },
  dialog: {
    background: "#ffffff",
    borderRadius: "10px",
    padding: "24px",
    width: "100%",
    maxWidth: "420px",
    boxShadow: "0 10px 30px rgba(0,0,0,0.25)",
    fontFamily: "sans-serif",
  },
  title: { margin: "0 0 12px", fontSize: "20px", color: "#0f172a" },
  text: { margin: "0 0 16px", fontSize: "14px", color: "#334155", lineHeight: 1.5 },
  error: { color: "#dc2626", fontSize: "14px", margin: "0 0 12px" },
  actions: { display: "flex", justifyContent: "flex-end", gap: "10px" },
  cancelBtn: {
    padding: "8px 16px",
    borderRadius: "6px",
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    cursor: "pointer",
  },
  deleteBtn: {
    padding: "8px 16px",
    borderRadius: "6px",
    border: "none",
    background: "#dc2626",
    color: "#ffffff",
    fontWeight: 600,
    cursor: "pointer",
  },
};
