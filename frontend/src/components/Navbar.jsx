import { Link } from "react-router-dom";

export default function Navbar({ title = "Radiology Information System", onLogout, staff }) {
  return (
    <header style={styles.header}>
      <div style={styles.brand}><Link to="/" style={styles.home}>Radiology</Link><span>{title}</span></div>
      <nav style={styles.nav} aria-label="Main navigation">
        {staff?.role === "Admin" && <Link to="/admin/dashboard" style={styles.link}>Dashboard</Link>}
        {staff?.role === "Patient" ? <Link to={staff.patientId ? `/patients/${staff.patientId}` : "/"} style={styles.link}>My profile & appointments</Link> : <Link to="/patients" style={styles.link}>Patients</Link>}
      </nav>
      <button type="button" onClick={onLogout} style={styles.logoutBtn}>
        Log out
      </button>
    </header>
  );
}

const styles = {
  header: {
    display: "flex",
    justifyContent: "space-between",
    alignItems: "center",
    padding: "14px 24px",
    backgroundColor: "#f8fafc",
    borderBottom: "1px solid #e2e8f0",
  },
  brand: {
    fontWeight: 600,
    fontSize: "16px",
    color: "#1e293b",
  },
  home: { color: "#0f766e", textDecoration: "none", marginRight: 16 },
  nav: { marginLeft: "auto", marginRight: 18, display: "flex", gap: 16 },
  link: { color: "#0f766e", fontSize: 14, textDecoration: "none", fontWeight: 600 },
  logoutBtn: {
    background: "transparent",
    border: "1px solid #cbd5e1",
    borderRadius: "6px",
    padding: "6px 12px",
    cursor: "pointer",
    color: "#334155",
  },
};
