import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import Pagination from "../components/Pagination";
import DeleteConfirmModal from "../components/DeleteConfirmModal";
import { getPatients, getPhotoFullUrl, deletePatient } from "../api/patientApi";

const PAGE_SIZE = 5;

export default function PatientsListPage({ onLogout }) {
  const navigate = useNavigate();
  const [data, setData] = useState({
    items: [],
    page: 1,
    pageSize: PAGE_SIZE,
    totalCount: 0,
    totalPages: 1,
  });
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  // Member 5: delete state
  const [patientToDelete, setPatientToDelete] = useState(null);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState("");

  const loadPatients = async (targetPage) => {
    try {
      setLoading(true);
      setError("");
      const result = await getPatients(targetPage, PAGE_SIZE);
      setData(result);
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login");
        return;
      }
      setError(err.message || "Could not load patients.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadPatients(page);
  }, [page]);

  const openDelete = (patient) => {
    setDeleteError("");
    setPatientToDelete(patient);
  };

  const closeDelete = () => {
    if (deleting) return;
    setPatientToDelete(null);
    setDeleteError("");
  };

  const confirmDelete = async () => {
    if (!patientToDelete) return;
    try {
      setDeleting(true);
      setDeleteError("");
      await deletePatient(patientToDelete.patientId);
      setPatientToDelete(null);

      // Edge case: the deleted row was the only one on this page (e.g. last item on
      // page 3) -> go back one page. Changing `page` triggers the useEffect reload.
      if (data.items.length === 1 && page > 1) {
        setPage(page - 1);
      } else {
        await loadPatients(page);
      }
    } catch (err) {
      if (err.message === "UNAUTHORIZED") {
        navigate("/login");
        return;
      }
      if (err.message === "NOT_FOUND") {
        // Already deleted elsewhere: close the dialog and refresh the table.
        setPatientToDelete(null);
        await loadPatients(page);
        return;
      }
      setDeleteError(err.message || "Could not delete patient.");
    } finally {
      setDeleting(false);
    }
  };

  return (
    <div style={styles.container}>
      <Navbar title="Radiology Information System" onLogout={onLogout} />

      <main style={styles.main}>
        <div style={styles.topBar}>
          <h1 style={styles.heading}>Patients</h1>
          <button
            type="button"
            disabled={deleting}
            onClick={() => navigate("/patients/register")}
            style={styles.registerBtn}
          >
            + Register patient
          </button>
        </div>

        {error && <p style={styles.error}>{error}</p>}

        {loading ? (
          <p>Loading patients...</p>
        ) : (
          <table style={styles.table}>
            <thead>
              <tr>
                <th style={styles.th}>Photo</th>
                <th style={styles.th}>ID</th>
                <th style={styles.th}>Patient name</th>
                <th style={styles.th}>Date of birth</th>
                <th style={styles.th}>Contact</th>
                <th style={styles.th}>Actions</th>
              </tr>
            </thead>
            <tbody>
              {data.items.length === 0 ? (
                <tr>
                  <td colSpan="6" style={styles.emptyCell}>
                    No patients registered yet.
                  </td>
                </tr>
              ) : (
                data.items.map((patient) => (
                  <tr key={patient.patientId} style={styles.tr}>
                    <td style={styles.td}>
                      {patient.photoUrl ? (
                        <img
                          src={getPhotoFullUrl(patient.photoUrl)}
                          alt={patient.fullName}
                          style={styles.thumbnail}
                        />
                      ) : (
                        <div style={styles.noPhoto}>No photo</div>
                      )}
                    </td>
                    <td style={styles.td}>{patient.patientId}</td>
                    <td style={styles.td}>{patient.fullName}</td>
                    <td style={styles.td}>{patient.dateOfBirth}</td>
                    <td style={styles.td}>{patient.contactInfo}</td>
                    <td style={styles.td}>
                      <button
                        type="button"
                        disabled={deleting}
                        onClick={() => navigate(`/patients/${patient.patientId}/edit`)}
                        style={styles.editBtn}
                      >
                        Edit
                      </button>
                      <button
                        type="button"
                        disabled={deleting}
                        onClick={() => openDelete(patient)}
                        style={styles.deleteBtn}
                      >
                        Delete
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        )}

        <Pagination
          page={data.page}
          totalPages={data.totalPages}
          onPageChange={(newPage) => setPage(newPage)}
        />
      </main>

      <DeleteConfirmModal
        isOpen={patientToDelete !== null}
        patientId={patientToDelete?.patientId}
        patientName={patientToDelete?.fullName}
        busy={deleting}
        error={deleteError}
        onConfirm={confirmDelete}
        onCancel={closeDelete}
      />
    </div>
  );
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
  },
  topBar: { display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "16px" },
  heading: { margin: 0, fontSize: "24px", color: "#0f172a" },
  registerBtn: {
    backgroundColor: "#0f766e",
    color: "#ffffff",
    border: "none",
    padding: "10px 16px",
    borderRadius: "6px",
    cursor: "pointer",
    fontWeight: 600,
  },
  table: { width: "100%", borderCollapse: "collapse" },
  th: { textAlign: "left", padding: "12px", borderBottom: "2px solid #e2e8f0", color: "#475569", fontSize: "14px" },
  tr: { borderBottom: "1px solid #f1f5f9" },
  td: { padding: "12px", fontSize: "14px", color: "#1e293b", verticalAlign: "middle" },
  emptyCell: { textAlign: "center", padding: "24px", color: "#64748b" },
  thumbnail: { width: "40px", height: "40px", borderRadius: "6px", objectFit: "cover", border: "1px solid #cbd5e1" },
  noPhoto: {
    width: "40px",
    height: "40px",
    borderRadius: "6px",
    border: "1px dashed #cbd5e1",
    color: "#94a3b8",
    fontSize: "9px",
    display: "flex",
    alignItems: "center",
    justifyContent: "center",
    textAlign: "center",
  },
  editBtn: { marginRight: "10px", background: "transparent", border: "none", color: "#0f766e", cursor: "pointer", fontWeight: 600 },
  deleteBtn: { background: "transparent", border: "none", color: "#dc2626", cursor: "pointer", fontWeight: 600 },
  error: { color: "#dc2626", marginBottom: "12px" },
};
