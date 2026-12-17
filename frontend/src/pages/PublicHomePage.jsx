import { useState } from "react";
import { Link } from "react-router-dom";
import { submitInquiry } from "../api/contactApi";
import "./PublicPages.css";

export default function PublicHomePage({ staff, onLogout }) {
  const [form, setForm] = useState({ fullName: "", email: "", phone: "", message: "" });
  const [state, setState] = useState({ busy: false, error: "", success: false });
  function change(event) { setForm({ ...form, [event.target.name]: event.target.value }); }
  async function submit(event) {
    event.preventDefault(); setState({ busy: true, error: "", success: false });
    try { await submitInquiry(form); setForm({ fullName: "", email: "", phone: "", message: "" }); setState({ busy: false, error: "", success: true }); }
    catch (err) { setState({ busy: false, error: err.message, success: false }); }
  }
  return <main className="public-shell"><header className="public-nav"><Link className="public-brand" to="/">Radiology Care</Link><nav><a href="#care">Our care</a><a href="#contact">Contact</a>{staff ? <><Link to={staff.role === "Patient" && staff.patientId ? `/patients/${staff.patientId}` : "/patients"}>My portal</Link><button type="button" className="nav-cta" style={styles.logoutButton} onClick={onLogout}>Log out</button></> : <><Link to="/login">Sign in</Link><Link className="nav-cta" to="/register">Create account</Link></>}</nav></header>
    <section className="hero"><div className="hero-copy"><p className="eyebrow">RADIOLOGY, MADE CLEAR</p><h1>Imaging care with you at every step.</h1><p>From referral and scan to results and follow-up, our radiology team keeps your care connected.</p><div className="hero-actions"><a className="primary-button" href="#contact">Contact our team</a><Link className="secondary-button" to={staff ? "/patients" : "/register"}>{staff ? "Open patient portal" : "Create patient account"}</Link></div></div><div className="hero-art" aria-label="Radiology imaging illustration" role="img"><div className="scan-ring"><div className="scan-core">✚</div></div><span className="art-label">Care, connected</span></div></section>
    <section id="care" className="care-section"><p className="eyebrow">YOUR RADIOLOGY JOURNEY</p><h2>One connected path to answers</h2><div className="care-grid"><article><span>01</span><h3>Request</h3><p>Your clinician sends a scan referral and our team helps coordinate next steps.</p></article><article><span>02</span><h3>Scan</h3><p>Our imaging team guides you through your appointment and scan.</p></article><article><span>03</span><h3>Report</h3><p>A radiologist reviews your images and prepares a clear report for your care team.</p></article><article><span>04</span><h3>Follow up</h3><p>Your results support the next conversation in your care journey.</p></article></div></section>
    <section id="contact" className="contact-section"><div><p className="eyebrow">WE’RE HERE TO HELP</p><h2>Contact the radiology team</h2><p>Send a question or request and our team will follow up with you.</p><div className="contact-note">For urgent medical concerns, contact your clinician or local emergency services.</div></div><form className="contact-form" onSubmit={submit}>{state.error && <div className="public-alert" role="alert">{state.error}</div>}{state.success && <div className="public-success" role="status">Thanks. Your message has been sent.</div>}<label>Full name<input name="fullName" autoComplete="name" maxLength="120" required value={form.fullName} onChange={change}/></label><label>Email<input name="email" type="email" autoComplete="email" required value={form.email} onChange={change}/></label><label>Phone <span>(optional)</span><input name="phone" type="tel" maxLength="40" autoComplete="tel" value={form.phone} onChange={change}/></label><label>How can we help?<textarea name="message" rows="4" maxLength="4000" required value={form.message} onChange={change}/></label><button className="primary-button" disabled={state.busy}>{state.busy ? "Sending…" : "Send message"}</button></form></section>
    <footer className="public-footer"><Link className="public-brand" to="/">Radiology Care</Link><span>Patient-centered imaging services</span></footer></main>;
}

const styles = {
  logoutButton: {
    border: 0,
    cursor: "pointer",
    font: "inherit",
  },
};
