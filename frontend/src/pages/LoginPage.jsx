import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { getCurrentStaff, login } from "../api/authApi";
import { Link } from "react-router-dom";
import "./LoginPage.css";

// Browser-side check for fast feedback. The backend validates again.
function validate(email, password) {
  const errors = {};
  if (!email.trim()) errors.email = "Email is required.";
  else if (!/^\S+@\S+\.\S+$/.test(email.trim())) errors.email = "Enter a valid email address.";
  if (!password) errors.password = "Password is required.";
  return errors;
}

// onLoggedIn(staff) is passed by App.jsx so the whole app learns who logged in.
export default function LoginPage({ onLoggedIn }) {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [fieldErrors, setFieldErrors] = useState({});
  const [formError, setFormError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  // Already signed in (valid cookie)? Skip the form.
  useEffect(() => {
    getCurrentStaff()
      .then((staff) => {
        if (staff) {
          onLoggedIn(staff);
          navigate(staff.role === "Patient" && staff.patientId ? `/patients/${staff.patientId}` : "/patients", { replace: true });
        }
      })
      .catch(() => {});
  }, [navigate, onLoggedIn]);

  async function handleSubmit(event) {
    event.preventDefault();
    setFormError("");

    const errors = validate(email, password);
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setSubmitting(true);
    try {
      const staff = await login(email.trim(), password);
      onLoggedIn(staff);
      navigate(staff.role === "Patient" && staff.patientId ? `/patients/${staff.patientId}` : "/patients", { replace: true });
    } catch (error) {
      if (error.status === 400) setFieldErrors(error.errors);
      else if (error.status === 401) setFormError("Email or password is incorrect. Check both and try again.");
      else setFormError("Could not reach the server. Check that the backend is running.");
      setSubmitting(false);
    }
  }

  return (
    <main className="login">
      <aside className="login__panel">
        <div className="login__scale" aria-hidden="true" />
        <div className="login__intro">
          <h1>Radiology Department</h1>
          <p>Patient records for authorised staff.</p>
        </div>
      </aside>

      <section className="login__main">
        <form className="login__form" onSubmit={handleSubmit} noValidate>
          <h2>Sign in</h2>
          <p className="login__signup">Patient? <Link to="/register">Create an account</Link></p>

          {formError && (
            <p className="login__alert" role="alert">
              {formError}
            </p>
          )}

          <div className="login__field">
            <label htmlFor="email">Email</label>
            <input
              id="email"
              type="email"
              autoComplete="username"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              aria-invalid={Boolean(fieldErrors.email)}
              aria-describedby={fieldErrors.email ? "email-error" : undefined}
            />
            {fieldErrors.email && (
              <p className="login__error" id="email-error">
                {fieldErrors.email}
              </p>
            )}
          </div>

          <div className="login__field">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              aria-invalid={Boolean(fieldErrors.password)}
              aria-describedby={fieldErrors.password ? "password-error" : undefined}
            />
            {fieldErrors.password && (
              <p className="login__error" id="password-error">
                {fieldErrors.password}
              </p>
            )}
          </div>

          <button className="login__submit" type="submit" disabled={submitting}>
            {submitting ? "Signing in…" : "Sign in"}
          </button>
        </form>
      </section>
    </main>
  );
}
