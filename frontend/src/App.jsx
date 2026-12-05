import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";
import PatientsListPage from "./pages/PatientsListPage";
import ProtectedRoute from "./components/ProtectedRoute";
import RegisterPatientPage from "./pages/RegisterPatientPage";

export default function App() {
  // TODO (Member 1): Replace with real auth state from GET /api/auth/me
  const isAuthenticated = true;
  const isLoading = false;
  const handleLogout = () => alert("Logout will be wired by Member 1");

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
        {/* TODO (Member 1): <Route path="/login" element={<LoginPage />} /> */}
        <Route
          path="/patients/register"
          element={
            <ProtectedRoute isAuthenticated={isAuthenticated} isLoading={isLoading}>
              <RegisterPatientPage />
            </ProtectedRoute>
          }
        />
        {/* TODO (Member 4): <Route path="/patients/:id/edit" element={<ProtectedRoute ...><EditPatientPage /></ProtectedRoute>} /> */}
        <Route path="*" element={<Navigate to="/patients" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
