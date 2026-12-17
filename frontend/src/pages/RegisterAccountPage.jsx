import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { register } from "../api/authApi";
import "./PublicPages.css";

export default function RegisterAccountPage({ onRegistered }) {
  const navigate = useNavigate();
  const [form, setForm] = useState({ fullName: "", email: "", password: "", dateOfBirth: "", contactInfo: "" });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  function change(event) { setForm({ ...form, [event.target.name]: event.target.value }); }
  async function submit(event) {
    event.preventDefault(); setError(""); setBusy(true);
    try { const user = await register(form); onRegistered(user); navigate(user.patientId ? `/patients/${user.patientId}` : "/", { replace: true }); }
    catch (err) { setError(err.message || "Could not create the account."); }
    finally { setBusy(false); }
  }
  return <main className="public-shell"><header className="public-nav"><Link className="public-brand" to="/">Radiology Care</Link><Link to="/login">Sign in</Link></header><section className="account-card"><p className="eyebrow">PATIENT ACCOUNT</p><h1>Create your account</h1><p className="muted">Register to access your radiology care.</p>{error && <div className="public-alert" role="alert">{error}</div>}<form onSubmit={submit} className="account-form">
    <label>Full name<input name="fullName" autoComplete="name" maxLength="120" required value={form.fullName} onChange={change}/></label>
    <label>Email<input name="email" type="email" autoComplete="email" required value={form.email} onChange={change}/></label>
    <label>Password<input name="password" type="password" autoComplete="new-password" minLength="8" maxLength="100" required value={form.password} onChange={change}/></label>
    <label>Date of birth<input name="dateOfBirth" type="date" max={new Date().toISOString().slice(0,10)} required value={form.dateOfBirth} onChange={change}/></label>
    <label>Contact information<input name="contactInfo" autoComplete="tel" maxLength="150" required value={form.contactInfo} onChange={change}/></label>
    <button className="primary-button" disabled={busy}>{busy ? "Creating account…" : "Create account"}</button>
  </form><p className="muted center">Already registered? <Link to="/login">Sign in</Link></p></section></main>;
}
