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

// GET /api/patients/:id -> { patientId, fullName, dateOfBirth, contactInfo, photoUrl }
export async function getPatientById(id) {
  const response = await fetch(`${API_BASE}/api/patients/${id}`, {
    method: "GET",
    credentials: "include",
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 404) throw new Error("NOT_FOUND");
  if (!response.ok) throw new Error("Could not load the patient.");
  return response.json();
}

// GET /api/patients/:id/profile
// -> { patient, workflows: [...], timeline: [...] }  (Phase 2, Person 2)
// 403 = a patient-session opening somebody else's profile.
export async function getPatientProfile(id) {
  const response = await fetch(`${API_BASE}/api/patients/${id}/profile`, {
    method: "GET",
    credentials: "include",
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 403) throw new Error("FORBIDDEN");
  if (response.status === 404) throw new Error("NOT_FOUND");
  if (!response.ok) throw new Error("Could not load the patient profile.");
  return response.json();
}

// PUT /api/patients/:id (multipart/form-data; photo is optional)
export async function updatePatient(id, formData) {
  const response = await fetch(`${API_BASE}/api/patients/${id}`, {
    method: "PUT",
    credentials: "include",
    body: formData,
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 404) throw new Error("NOT_FOUND");
  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const validation = result.errors ? Object.values(result.errors).flat().join(" ") : "";
    throw new Error(validation || result.message || "Could not update patient.");
  }
  return result;
}
// DELETE /api/patients/:id -> { deletedId }
export async function deletePatient(id) {
  const response = await fetch(`${API_BASE}/api/patients/${id}`, {
    method: "DELETE",
    credentials: "include",
  });

  if (response.status === 401) throw new Error("UNAUTHORIZED");
  if (response.status === 404) throw new Error("NOT_FOUND");
  const result = await response.json().catch(() => ({}));
  if (!response.ok) throw new Error(result.message || "Could not delete patient.");
  return result;
}
