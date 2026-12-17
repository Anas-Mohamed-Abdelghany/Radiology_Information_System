import { useEffect, useState } from "react";
import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";
import PatientsListPage from "./pages/PatientsListPage";
import ProtectedRoute from "./components/ProtectedRoute";
import RegisterPatientPage from "./pages/RegisterPatientPage";
import EditPatientPage from "./pages/EditPatientPage";
import PatientProfilePage from "./pages/PatientProfilePage";
import LoginPage from "./pages/LoginPage";
import { getCurrentStaff, logout } from "./api/authApi";
import PublicHomePage from "./pages/PublicHomePage";
import RegisterAccountPage from "./pages/RegisterAccountPage";
export default function App() {
  // Real auth state from GET /api/auth/me
  const [staff, setStaff] = useState(null);
  const [isLoading, setIsLoading] = useState(true);
  const [logoutError, setLogoutError] = useState("");

  useEffect(() => {
    getCurrentStaff()
      .then(setStaff)
      .catch(() => setStaff(null))
      .finally(() => setIsLoading(false));
  }, []);

  const isAuthenticated = staff !== null;

  // The backend deletes the cookie. If that request fails we must not fake a
  // logged-out UI while the session cookie may still be active, so we ask the
  // server who we are and only clear the UI once the session is really gone.
  async function handleLogout() {
    setLogoutError("");
    try {
      await logout();
      setStaff(null);
    } catch {
      let stillSignedIn = false;
      try {
        stillSignedIn = (await getCurrentStaff()) !== null;
      } catch {
        stillSignedIn = false;
      }
      if (stillSignedIn) {
        setLogoutError(
          "Could not reach the server to log out. You are still signed in — please try again."
        );
        return;
      }
      setStaff(null);
    }
  }

  function handleLoggedIn(nextStaff) {
    setLogoutError("");
    setStaff(nextStaff);
  }

  return (
    <>
      {logoutError && (
        <div role="alert" style={styles.banner}>
          {logoutError}
        </div>
      )}

      <BrowserRouter>
        <Routes>
          <Route path="/" element={<PublicHomePage staff={staff} onLogout={handleLogout} />} />
          <Route path="/register" element={<RegisterAccountPage onRegistered={handleLoggedIn} />} />
          <Route
            path="/patients"
            element={
              <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading} staff={staff} allowedRoles={["Doctor", "Staff", "Admin"]}>
                <PatientsListPage onLogout={handleLogout} staff={staff} />
              </ProtectedRoute>
            }
          />
          <Route path="/login" element={<LoginPage onLoggedIn={handleLoggedIn} />} />
          {/* Phase 2 (Person 2): patient profile + radiology workflow timeline.
              React Router ranks the static "/patients/register" above "/patients/:id",
              so both this route and the edit route below keep matching correctly. */}
          <Route
            path="/patients/:id"
            element={
              <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading} staff={staff} allowedRoles={["Patient", "Doctor", "Staff", "Admin"]}>
                <PatientProfilePage onLogout={handleLogout} staff={staff} />
              </ProtectedRoute>
            }
          />
          <Route
            path="/patients/register"
            element={
              <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading} staff={staff} allowedRoles={["Staff", "Admin"]}>
                <RegisterPatientPage onLogout={handleLogout} staff={staff} />
              </ProtectedRoute>
            }
          />
          <Route
            path="/patients/:id/edit"
            element={
              <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading} staff={staff} allowedRoles={["Staff", "Admin"]}>
                <EditPatientPage onLogout={handleLogout} staff={staff} />
              </ProtectedRoute>
            }
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </>
  );
}

const styles = {
  banner: {
    position: "fixed",
    top: 0,
    left: 0,
    right: 0,
    zIndex: 2000,
    padding: "10px 16px",
    background: "#fef2f2",
    borderBottom: "1px solid #fecaca",
    color: "#b91c1c",
    fontFamily: "sans-serif",
    fontSize: 14,
    textAlign: "center",
  },
};
