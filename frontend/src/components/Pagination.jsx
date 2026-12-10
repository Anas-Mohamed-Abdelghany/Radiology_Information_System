export default function Pagination({ page, totalPages, onPageChange }) {
  const pages = Array.from({ length: totalPages }, (_, idx) => idx + 1);

  return (
    <div style={styles.wrapper}>
      <span style={styles.info}>
        Page {page} of {totalPages}
      </span>

      <div style={styles.controls}>
        <button
          type="button"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
          style={styles.btn}
        >
          &lt; Prev
        </button>

        {pages.map((p) => (
          <button
            key={p}
            type="button"
            onClick={() => onPageChange(p)}
            style={{
              ...styles.btn,
              ...(p === page ? styles.activeBtn : {}),
            }}
          >
            {p}
          </button>
        ))}

        <button
          type="button"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
          style={styles.btn}
        >
          Next &gt;
        </button>
      </div>
    </div>
  );
}

const styles = {
  wrapper: {
    display: "flex",
    justifyContent: "space-between",
    alignItems: "center",
    marginTop: "16px",
  },
  info: { fontSize: "14px", color: "#64748b" },
  controls: { display: "flex", gap: "6px" },
  btn: {
    padding: "6px 12px",
    borderRadius: "6px",
    border: "1px solid #cbd5e1",
    background: "#ffffff",
    cursor: "pointer",
  },
  activeBtn: {
    background: "#0f766e",
    color: "#ffffff",
    // Full `border` instead of `borderColor`: mixing the shorthand with a
    // longhand makes React warn about conflicting style properties.
    border: "1px solid #0f766e",
    fontWeight: 600,
  },
};
