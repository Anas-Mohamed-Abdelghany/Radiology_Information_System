const API_BASE = import.meta.env.VITE_API_URL || "http://localhost:5000";

export async function submitInquiry(payload) {
  const response = await fetch(`${API_BASE}/api/contact`, {
    method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(payload),
  });
  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const validation = result.errors ? Object.values(result.errors).flat().join(" ") : "";
    throw new Error(validation || result.message || "Could not send your message.");
  }
  return result;
}
