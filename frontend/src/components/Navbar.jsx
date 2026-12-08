export default function Navbar({ title = "Radiology Information System", onLogout }) {
  return (
    <header style={styles.header}>
      <div style={styles.brand}>{title}</div>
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
  logoutBtn: {
    background: "transparent",
    border: "1px solid #cbd5e1",
    borderRadius: "6px",
    padding: "6px 12px",
    cursor: "pointer",
    color: "#334155",
  },
};
