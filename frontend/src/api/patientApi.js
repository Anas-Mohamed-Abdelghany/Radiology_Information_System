const API_BASE = import.meta.env.VITE_API_URL || "http://localhost:5000";

export async function getPatients(page = 1, limit = 5) {
  const response = await fetch(`${API_BASE}/api/patients?page=${page}&limit=${limit}`, {
    method: "GET",
    credentials: "include",
  });

  if (response.status === 401) {
    throw new Error("UNAUTHORIZED");
  }

  if (!response.ok) {
    throw new Error("Failed to fetch patients.");
  }

  return response.json();
}

export function getPhotoFullUrl(photoUrl) {
  if (!photoUrl) return "";
  if (photoUrl.startsWith("http")) return photoUrl;
  return `${API_BASE}${photoUrl}`;
}

export async function createPatient(formData) {
  const response = await fetch(`${API_BASE}/api/patients`, {
    method: "POST",
    credentials: "include",
    body: formData,
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const validation = result.errors ? Object.values(result.errors).flat().join(" ") : "";
    throw new Error(validation || result.message || "Could not register patient.");
  }
  return result;
}
// TODO (Member 4): export async function getPatientById(id) { ... }
// TODO (Member 4): export async function updatePatient(id, formData) { ... }
// TODO (Member 5): export async function deletePatient(id) { ... }
