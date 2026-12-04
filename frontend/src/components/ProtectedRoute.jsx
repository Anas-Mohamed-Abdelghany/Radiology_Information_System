import { Navigate } from "react-router-dom";

export default function ProtectedRoute({ isAuthenticated, isLoading, children }) {
  if (isLoading) {
    return <div style={{ padding: "24px" }}>Checking session...</div>;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return children;
}
