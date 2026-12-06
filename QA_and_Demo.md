# Person 5: QA Checklist and Demo Script

Assumes backend on `http://localhost:5000`, frontend on `http://localhost:5173`.
Use `localhost` everywhere. Do NOT mix `localhost` and `127.0.0.1` (see "Known risks").

Demo login (all 3 staff): `sara.hassan@radiology.local` / `Radiology#2026`

---

## A. Rebuild from an empty database (Option A)

```bash
dropdb --if-exists radiology_his
createdb radiology_his
psql -d radiology_his -f database/01_schema.sql
psql -d radiology_his -f database/02_seed.sql

psql -d radiology_his -c "SELECT count(*) FROM staff;"      # expect 3
psql -d radiology_his -c "SELECT count(*) FROM patients;"   # expect 12
```

- [ ] Both scripts run with no errors on a brand-new database
- [ ] Seed script is safe to run twice (no duplicate staff or patients, and any blank `photo_path` gets its sample avatar filled in)
- [ ] All 12 seeded patients show a sample avatar (`sample-1.png` … `sample-4.png`)
- [ ] `pgcrypto` extension creates without superuser problems on the demo machine
- [ ] Backend starts and `appsettings.json` connection string points at `radiology_his`
- [ ] Login works with the seeded password (confirms the bcrypt hash from pgcrypto is accepted by BCrypt.Net)

## B. Logged-out users are blocked

```bash
# No cookie -> every call must be 401
curl -i http://localhost:5000/api/patients
curl -i http://localhost:5000/api/patients/1
curl -i -X DELETE http://localhost:5000/api/patients/1
curl -i http://localhost:5000/api/auth/me
```

- [ ] All four return `401` (not 200, not a 302 redirect)
- [ ] Browser: open `/patients`, `/patients/register`, `/patients/1/edit` while logged out -> redirected to `/login`
- [ ] After clicking Log out, pressing the browser Back button does not show patient data
- [ ] After Log out, `GET /api/auth/me` returns 401

## C. Delete API (with a valid session)

```bash
curl -c jar.txt -H "Content-Type: application/json" \
  -d '{"email":"sara.hassan@radiology.local","password":"Radiology#2026"}' \
  http://localhost:5000/api/auth/login

curl -i -b jar.txt -X DELETE http://localhost:5000/api/patients/999    # expect 404
curl -i -b jar.txt -X DELETE http://localhost:5000/api/patients/12     # expect 200 {"deletedId":12}
curl -i -b jar.txt -X DELETE http://localhost:5000/api/patients/12     # now 404
curl -i -b jar.txt -X DELETE http://localhost:5000/api/patients/abc    # expect 404 (route constraint)
```

- [ ] Existing id -> `200 { deletedId }`
- [ ] Missing id -> `404` with a message
- [ ] Row is really gone: `SELECT * FROM patients WHERE patient_id = 12;` returns nothing
- [ ] Patient with a photo: file is removed from `backend/wwwroot/uploads/patients/`
- [ ] Seeded patient (shared `sample-*.png`) deletes with no error **and the shared avatar still exists on disk** for the other seeded patients
- [ ] Other patients' photos are untouched

## D. Photos survive refresh

- [ ] Register a patient with a JPG, thumbnail shows in the list
- [ ] Press `F5` on `/patients`, thumbnail still shows
- [ ] Hard refresh (`Ctrl+Shift+R`), still shows
- [ ] Open the photo URL directly: `http://localhost:5000/uploads/patients/<file>` loads
- [ ] Edit patient, replace photo: new thumbnail shows, old file is gone from disk
- [ ] Upload a `.txt` renamed to `.jpg`, rejected with a clear message
- [ ] Upload a file over 5 MB, rejected

## E. Frontend delete behavior

- [ ] Clicking Delete opens the modal with the correct name and ID (nothing is deleted yet)
- [ ] Cancel, Esc, and clicking the dark background all close the modal and delete nothing
- [ ] Confirm removes the row and the table refreshes immediately (no manual reload)
- [ ] Buttons are disabled and show "Deleting..." while the request runs
- [ ] 12 patients = 3 pages (5/5/2). Delete both patients on page 3 -> after the second delete the view jumps to page 2 and "Page 2 of 2" shows
- [ ] Delete the only remaining patient on page 1 -> shows "No patients registered yet."
- [ ] Session expires mid-delete -> redirected to `/login`
- [ ] Backend down during delete -> error is shown inside the modal, modal stays open

## F. Regression of the other members' features

- [ ] Register: validation messages for empty name, future DOB, empty contact, missing photo
- [ ] Register: new patient gets the next unique `patient_id`
- [ ] Edit: form is pre-filled, saving without a new photo keeps the old photo
- [ ] Edit: `dateOfBirth` is not off by one day after save
- [ ] Pagination: Prev disabled on page 1, Next disabled on last page, "Page X of Y" correct

## Known risks to raise with the team

1. **localhost vs 127.0.0.1.** The API base URL is `http://localhost:5000` and `bun run dev` now binds to `localhost`, so the `SameSite=Lax` session cookie stays same-site. If you force `http://127.0.0.1:5173`, that cookie is treated as cross-site and the app looks logged out. Demo on `localhost` only.
2. **Seed patients share four avatars** (`sample-1.png` … `sample-4.png`, tracked in Git). `FileStorageService` refuses to delete any file whose name starts with `sample-`, so deleting or editing one seeded patient never breaks another's picture. A patient with no photo at all (`photo_path = ''`) still renders the "No photo" tile.
3. **Error middleware returns `exception.Message` to the client** (`detail`). Fine for a class demo, but mention it if asked about production.
4. **Uploaded photos are public** (static files, no auth). Acceptable for Phase 1, worth knowing if asked.

---

## Live demo script (about 6 to 8 minutes)

Before the demo: fresh DB from section A, backend and frontend running, two small JPGs ready on the desktop, browser on `http://localhost:5173`, DevTools closed.

| # | Who | Action | What to say / show |
|---|-----|--------|--------------------|
| 1 | P1 | Open `/patients` while logged out | "Patient pages are protected. We get redirected to login." |
| 2 | P1 | Log in as Dr. Sara Hassan | Navbar shows the department. |
| 3 | P2 | Show the table | Photo, ID, Name, DOB, Contact, 5 per page, "Page 1 of 3". Click Next / Prev / page numbers. |
| 4 | P3 | Register a patient with a photo | Show validation error first (empty name), then submit a valid one. The new row appears at the top of page 1 with its thumbnail. |
| 5 | P5 | Press `F5` | "The photo is stored on the server and still displays after refresh." Open the photo URL in a new tab. |
| 6 | P4 | Edit that patient: change contact, replace photo | Show pre-filled form, saved change in the table. |
| 7 | P5 | Click Delete on that patient | Modal asks for confirmation. Click Cancel first, then Delete again and confirm. Row disappears at once. Show the uploads folder: the file is gone. |
| 8 | P5 | Go to page 3 (2 patients) and delete both | After the last one, the view jumps back to page 2. |
| 9 | P1 | Click Log out | Returns to login. |
| 10 | P1 | Type `/patients` in the URL bar | Redirected to login. Optionally show `curl` returning 401. |

Backup plan: keep a second terminal with the `curl` commands from sections B and C ready, and keep a pre-built DB dump in case the live DB gets into a strange state.

**Likely questions from the instructor**
- Why delete the DB row before the file? If the DB delete fails we must not lose the photo; an orphan file is harmless, a missing photo is not.
- How is SQL injection prevented? EF Core parameterizes every query.
- How are passwords stored? bcrypt hashes, never plain text.
- Why is DOB a `YYYY-MM-DD` string? `DateOnly` formatted explicitly, so no timezone shift.
