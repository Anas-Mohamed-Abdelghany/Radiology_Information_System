import { Navigate } from "react-router-dom";

export default function ProtectedRoute({ isAuthenticated, isLoading, children, staff, allowedRoles }) {
  if (isLoading) {
    return <div style={{ padding: "24px" }}>Checking session...</div>;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  if (allowedRoles && !allowedRoles.includes(staff?.role)) return <Navigate to="/" replace />;

  return children;
}
