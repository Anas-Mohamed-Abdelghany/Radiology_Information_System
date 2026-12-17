// All calls to the auth endpoints live here. Pages never use fetch directly.
// credentials: "include" makes the browser send/receive the login cookie.
const API_BASE = import.meta.env.VITE_API_URL || "http://localhost:5000";

// POST /api/auth/login -> { staffId, fullName, email, role }
// Throws an Error with .status (401, 400...) and .errors (field errors from a 400).
export async function login(email, password) {
  const response = await fetch(`${API_BASE}/api/auth/login`, {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, password }),
  });

  if (!response.ok) {
    let data = null;
    try {
      data = await response.json();
    } catch {
      // response had no JSON body
    }
    const error = new Error(data?.message || "Login failed.");
    error.status = response.status;
    error.errors = data?.errors || {};
    throw error;
  }

  return response.json();
}

export async function register(payload) {
  const response = await fetch(`${API_BASE}/api/auth/register`, {
    method: "POST", credentials: "include", headers: { "Content-Type": "application/json" }, body: JSON.stringify(payload),
  });
  const result = await response.json().catch(() => ({}));
  if (!response.ok) {
    const validation = result.errors ? Object.values(result.errors).flat().join(" ") : "";
    throw new Error(validation || result.message || "Registration failed.");
  }
  return result;
}

// POST /api/auth/logout -> the backend deletes the login cookie.
export async function logout() {
  const response = await fetch(`${API_BASE}/api/auth/logout`, {
    method: "POST",
    credentials: "include",
  });

  if (!response.ok) {
    throw new Error("Logout failed.");
  }
}

// GET /api/auth/me -> the staff object, or null when nobody is logged in (401).
export async function getCurrentStaff() {
  const response = await fetch(`${API_BASE}/api/auth/me`, {
    method: "GET",
    credentials: "include",
  });

  if (response.status === 401) return null;
  if (!response.ok) throw new Error("Could not check the session.");

  return response.json();
}
