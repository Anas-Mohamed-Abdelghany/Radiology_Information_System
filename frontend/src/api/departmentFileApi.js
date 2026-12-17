// Department file calls (Phase 2, Person 3).
// All calls use credentials: "include" so the login cookie travels with them,
// and components never use fetch directly.
const API_BASE = import.meta.env.VITE_API_URL || "http://localhost:5000";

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

// GET /api/patients/:patientId/files -> array of DepartmentFileResponseDto
export async function getPatientFiles(patientId) {
  const response = await fetch(`${API_BASE}/api/patients/${patientId}/files`, {
    method: "GET",
    credentials: "include",
  });

  return readResponse(response, "Could not load department files.");
}

// POST /api/patients/:patientId/files -> 201 DepartmentFileResponseDto
export async function uploadPatientFile(patientId, { category, workflowId, file }) {
  const formData = new FormData();
  formData.append("category", category);
  if (workflowId) {
    formData.append("workflowId", String(workflowId));
  }
  formData.append("file", file);

  const response = await fetch(`${API_BASE}/api/patients/${patientId}/files`, {
    method: "POST",
    credentials: "include",
    body: formData,
  });

  return readResponse(response, "Could not upload department file.");
}

// DELETE /api/files/:fileId -> { deletedId }
export async function deleteDepartmentFile(fileId) {
  const response = await fetch(`${API_BASE}/api/files/${fileId}`, {
    method: "DELETE",
    credentials: "include",
  });

  return readResponse(response, "Could not delete department file.");
}

// Authenticated Blob fetch for secure preview (/api/files/:fileId/preview)
// or download (/api/files/:fileId/download) without relying on public URLs.
export async function fetchDepartmentFileBlob(fileId, mode = "preview") {
  const action = mode === "download" ? "download" : "preview";
  const response = await fetch(`${API_BASE}/api/files/${fileId}/${action}`, {
    method: "GET",
    credentials: "include",
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 403) throw new Error("FORBIDDEN");
  if (response.status === 404) throw new Error("NOT_FOUND");
  if (response.status === 415) throw new Error("UNSUPPORTED_PREVIEW");

  if (!response.ok) {
    const result = await response.json().catch(() => ({}));
    throw new Error(result.message || `Could not ${action} department file.`);
  }

  return response.blob();
}
