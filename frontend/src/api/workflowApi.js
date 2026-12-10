// Radiology workflow calls (Phase 2, Person 2).
// All calls use credentials: "include" so the login cookie travels with them,
// and pages never use fetch directly.
const API_BASE = import.meta.env.VITE_API_URL || "http://localhost:5000";

// Shared response handling: 401/403/404 become stable messages the pages can
// branch on, everything else carries the backend's validation text.
async function readResponse(response, fallbackMessage) {
  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 403) throw new Error("FORBIDDEN");
  if (response.status === 404) throw new Error("NOT_FOUND");

  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const validation = result.errors ? Object.values(result.errors).flat().join(" ") : "";
    throw new Error(validation || result.message || fallbackMessage);
  }
  return result;
}

// POST /api/patients/:patientId/workflows -> 201 workflow
export async function addWorkflow(patientId, payload) {
  const response = await fetch(`${API_BASE}/api/patients/${patientId}/workflows`, {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });

  return readResponse(response, "Could not add the radiology stage.");
}

// PUT /api/workflows/:workflowId -> 200 workflow
export async function updateWorkflow(workflowId, payload) {
  const response = await fetch(`${API_BASE}/api/workflows/${workflowId}`, {
    method: "PUT",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });

  return readResponse(response, "Could not update the radiology stage.");
}
