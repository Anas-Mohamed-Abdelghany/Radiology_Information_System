import { useEffect, useState } from "react";
import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";
import PatientsListPage from "./pages/PatientsListPage";
import ProtectedRoute from "./components/ProtectedRoute";
import RegisterPatientPage from "./pages/RegisterPatientPage";
import EditPatientPage from "./pages/EditPatientPage";
import LoginPage from "./pages/LoginPage";
import { getCurrentStaff, logout } from "./api/authApi";
export default function App() {
  // Real auth state from GET /api/auth/me
  const [staff, setStaff] = useState(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    getCurrentStaff()
      .then(setStaff)
      .catch(() => setStaff(null))
      .finally(() => setIsLoading(false));
  }, []);

  const isAuthenticated = staff !== null;

  // Backend deletes the cookie; clearing staff makes ProtectedRoute send us to /login.
  async function handleLogout() {
    try {
      await logout();
    } finally {
      setStaff(null);
    }
  }

  return (
    <BrowserRouter>
      <Routes>
        <Route
          path="/patients"
          element={
            <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading}>
              <PatientsListPage onLogout={handleLogout} />
            </ProtectedRoute>
          }
        />
        <Route path="/login" element={<LoginPage onLoggedIn={setStaff} />} />
        <Route
          path="/patients/register"
          element={
            <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading}>
              <RegisterPatientPage />
            </ProtectedRoute>
          }
        />
        <Route
          path="/patients/:id/edit"
          element={
            <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading}>
              <EditPatientPage onLogout={handleLogout} />
            </ProtectedRoute>
          }
        />
        <Route path="*" element={<Navigate to="/patients" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
