import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import Navbar from "../components/Navbar";
import Pagination from "../components/Pagination";
import DeleteConfirmModal from "../components/DeleteConfirmModal";
import { getPatients, getPhotoFullUrl, deletePatient } from "../api/patientApi";
import "./PatientsListPage.css";

const PAGE_SIZE = 5;

export default function PatientsListPage({ onLogout, staff }) {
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

  // Clicking anywhere on a row opens the profile — unless the user was selecting
  // text, or one of the row's own buttons handled the click already.
  const openProfile = (patient) => {
    if (deleting) return;
    const selection = window.getSelection?.()?.toString();
    if (selection) return;
    navigate(`/patients/${patient.patientId}`);
  };

  const goToRegister = () => navigate("/patients/register");

  const firstShown = data.totalCount === 0 ? 0 : (data.page - 1) * data.pageSize + 1;
  const lastShown = Math.min(data.page * data.pageSize, data.totalCount);

  return (
    <div className="pats">
      <Navbar title="Radiology Information System" onLogout={onLogout} staff={staff} />

      <main className="pats__main">
        <header className="pats__header">
          <div>
            <h1 className="pats__title">
              Patients
              <span className="pats__count">{data.totalCount}</span>
            </h1>
            <p className="pats__subtitle">
              Radiology records, newest registration first. Open a patient for the full profile.
            </p>
          </div>
          <button
            type="button"
            className="pats__register"
            disabled={deleting}
            onClick={goToRegister}
          >
            + Register patient
          </button>
        </header>

        {error && (
          <div className="pats__error" role="alert">
            <span>{error}</span>
            <button type="button" className="pats__retry" onClick={() => loadPatients(page)}>
              Try again
            </button>
          </div>
        )}

        {loading ? (
          <TableSkeleton rows={PAGE_SIZE} />
        ) : data.items.length === 0 ? (
          <div className="pats__card pats__empty">
            <div className="pats__emptyIcon" aria-hidden="true">
              <svg
                width="30"
                height="30"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.8"
                strokeLinecap="round"
                strokeLinejoin="round"
              >
                <rect x="3" y="3" width="18" height="18" rx="3" />
                <circle cx="12" cy="10" r="2.6" />
                <path d="M7 17.5c1.2-2 3-3 5-3s3.8 1 5 3" />
              </svg>
            </div>
            <p className="pats__emptyTitle">No patients registered yet.</p>
            <p className="pats__emptyText">
              Register the first patient to create a radiology record with a photo and contact
              details.
            </p>
            <button type="button" className="pats__register" onClick={goToRegister}>
              + Register patient
            </button>
          </div>
        ) : (
          <div className="pats__card">
            <table className="pats__table">
              <caption className="pats__srOnly">Registered patients</caption>
              <thead>
                <tr>
                  <th scope="col" className="pats__th">Photo</th>
                  <th scope="col" className="pats__th">ID</th>
                  <th scope="col" className="pats__th">Patient name</th>
                  <th scope="col" className="pats__th">Date of birth</th>
                  <th scope="col" className="pats__th">Contact</th>
                  <th scope="col" className="pats__th pats__th--right">Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((patient) => (
                  <tr
                    key={patient.patientId}
                    className="pats__tr"
                    onClick={() => openProfile(patient)}
                  >
                    <td className="pats__td pats__td--photo" data-label="Photo">
                      {patient.photoUrl ? (
                        <img
                          className="pats__avatar"
                          src={getPhotoFullUrl(patient.photoUrl)}
                          alt={patient.fullName}
                        />
                      ) : (
                        <div className="pats__noPhoto">No photo</div>
                      )}
                    </td>
                    <td className="pats__td pats__td--id" data-label="ID">
                      <span className="pats__id">#{patient.patientId}</span>
                    </td>
                    <td className="pats__td pats__td--name" data-label="Name">
                      {/* Clicking the name opens the Phase 2 profile page. */}
                      <button
                        type="button"
                        className="pats__name"
                        disabled={deleting}
                        onClick={(event) => {
                          event.stopPropagation();
                          navigate(`/patients/${patient.patientId}`);
                        }}
                      >
                        {patient.fullName}
                      </button>
                    </td>
                    <td className="pats__td pats__td--dob" data-label="Date of birth">
                      {patient.dateOfBirth}
                    </td>
                    <td className="pats__td pats__td--contact" data-label="Contact">
                      {patient.contactInfo}
                    </td>
                    <td className="pats__td pats__td--actions" data-label="Actions">
                      <div className="pats__actions">
                        <button
                          type="button"
                          className="pats__btn pats__btn--primary"
                          disabled={deleting}
                          onClick={(event) => {
                            event.stopPropagation();
                            navigate(`/patients/${patient.patientId}`);
                          }}
                        >
                          Profile
                        </button>
                        <button
                          type="button"
                          className="pats__btn pats__btn--ghost"
                          disabled={deleting}
                          onClick={(event) => {
                            event.stopPropagation();
                            navigate(`/patients/${patient.patientId}/edit`);
                          }}
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          className="pats__btn pats__btn--danger"
                          disabled={deleting}
                          onClick={(event) => {
                            event.stopPropagation();
                            openDelete(patient);
                          }}
                        >
                          Delete
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        <footer className="pats__footer">
          <span className="pats__showing">
            {data.totalCount === 0
              ? "No patients to show"
              : `Showing ${firstShown}–${lastShown} of ${data.totalCount} patients`}
          </span>
          <Pagination
            page={data.page}
            totalPages={data.totalPages}
            onPageChange={(newPage) => setPage(newPage)}
          />
        </footer>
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

// Shimmering placeholder rows, so the layout does not jump when data arrives.
function TableSkeleton({ rows }) {
  return (
    <div className="pats__card" aria-hidden="true">
      <div className="pats__skeletonHead" />
      {Array.from({ length: rows }, (_, index) => (
        <div className="pats__skeletonRow" key={index}>
          <span className="pats__sk pats__sk--avatar" />
          <span className="pats__sk pats__sk--id" />
          <span className="pats__sk pats__sk--name" />
          <span className="pats__sk pats__sk--date" />
          <span className="pats__sk pats__sk--contact" />
          <span className="pats__sk pats__sk--actions" />
        </div>
      ))}
    </div>
  );
}
