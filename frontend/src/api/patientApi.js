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

// TODO (Member 3): export async function createPatient(formData) { ... }
// TODO (Member 4): export async function getPatientById(id) { ... }
// TODO (Member 4): export async function updatePatient(id, formData) { ... }
// TODO (Member 5): export async function deletePatient(id) { ... }
