# Radiology Information System (Phase 1)

A small radiology patient-management system: an **ASP.NET Core Web API** with **Entity Framework Core on PostgreSQL** in the backend, and a **React (Vite)** frontend.

Phase 1 scope: staff login (cookie authentication), paginated patient list, patient registration/editing with a photo upload, and patient deletion.

## Tech stack

| Layer     | Technology                                                        |
| --------- | ----------------------------------------------------------------- |
| Backend   | ASP.NET Core Web API (`net7.0`), EF Core, Npgsql (PostgreSQL)     |
| API docs  | Swagger / Swashbuckle (`/swagger` in Development)                 |
| Database  | PostgreSQL, plain SQL scripts (Option A — **no EF Core migrations**) |
| Frontend  | React 18 + Vite + React Router (`react-router-dom` 6)             |

> **Note on the target framework:** the project currently targets `net7.0` because that is the SDK installed on the dev machine. To move to .NET 8, change `TargetFramework` to `net8.0` and bump `Npgsql.EntityFrameworkCore.PostgreSQL` to `8.0.4` in `backend/RadiologyHis.Api.csproj` — no C# changes needed.

## Project structure

```text
.
├── database/
│   ├── schema.sql                  # staff + patients + radiology_workflows tables (PostgreSQL)
│   ├── seed.sql                    # sample staff + patients + radiology workflow journeys
│   └── patient_audit.sql           # additive patient audit-trail upgrade
│
├── backend/                          # ASP.NET Core Web API project root
│   ├── RadiologyHis.Api.csproj
│   ├── appsettings.json
│   ├── Properties/launchSettings.json
│   ├── Program.cs
│   ├── Data/RadiologyDbContext.cs
│   ├── Models/                       # Patient.cs, Staff.cs, RadiologyWorkflow.cs
│   ├── DTOs/Auth/ , DTOs/Patient/ , DTOs/Workflow/
│   ├── Validation/Auth/ , Validation/Patient/ , Validation/Workflow/
│   ├── Services/Interfaces/ , Services/
│   ├── Controllers/                  # PatientsController.cs, AuthController.cs, WorkflowsController.cs
│   ├── Middlewares/                  # ErrorHandlingMiddleware.cs
│   └── wwwroot/uploads/patients/     # served at /uploads/patients/...
│
└── frontend/
    ├── index.html , vite.config.js , package.json
    └── src/
        ├── api/                      # patientApi.js, workflowApi.js, authApi.js
        ├── components/               # Navbar, Pagination, ProtectedRoute, DeleteConfirmModal
        ├── pages/                    # PatientsListPage, PatientProfilePage, LoginPage, RegisterPatientPage, EditPatientPage
        ├── App.jsx
        └── main.jsx
```

All Phase 1 layers are implemented, plus Phase 2's radiology workflow + patient profile (Person 2). The only intentionally empty file is `backend/wwwroot/uploads/patients/.gitkeep`, which keeps the uploads folder in Git.

## Prerequisites

- .NET SDK (7.0 or later — see the note above)
- PostgreSQL 13+ running on `localhost:5432`
- Node.js 18+ (or Bun)

## Database setup

```bash
# 1. create the database
psql -U postgres -c "CREATE DATABASE radiology_his;"

# 2. create the tables, then seed sample rows
psql -U postgres -d radiology_his -f database/schema.sql
psql -U postgres -d radiology_his -f database/seed.sql
psql -U postgres -d radiology_his -f database/patient_audit.sql
```

If you already have a Phase 1 database with a `staff` table, do **not** run `schema.sql` (it rebuilds the database tables). Upgrade that database in place, then add the demo accounts and contact table:

```bash
psql -U postgres -d radiology_his -f database/auth_roles_upgrade.sql
psql -U postgres -d radiology_his -f database/workflows_upgrade.sql
psql -U postgres -d radiology_his -f database/seed.sql
```

The upgrade renames `staff` to `users`, maps the old role names to the four supported roles, and preserves existing patient records. The workflow upgrade creates the Phase 2 workflow table if it is missing. Restart the backend after applying the scripts.

The schema mirrors the EF Core model exactly (`patients.patient_id`, `full_name`, `date_of_birth`, `contact_info`, `photo_path`, `created_at`, `updated_at`, plus `radiology_workflows.*` for Phase 2), so **do not** run `dotnet ef` migrations.

Seeded patients point at four tracked avatar files (`backend/wwwroot/uploads/patients/sample-1.png` … `sample-4.png`), so the demo list shows real thumbnails without anyone having to upload a photo first.

### Connection string

Keep the committed placeholder in `backend/appsettings.json` and put your real password in a local override instead. Copy the tracked template once:

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=radiology_his;Username=postgres;Password=YOUR_POSTGRES_PASSWORD"
```

In `backend/appsettings.Development.json` — a git-ignored file that takes precedence in Development — fill in your password:

```bash
cp backend/appsettings.Development.json.example backend/appsettings.Development.json
```

That template looks like this:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=radiology_his;Username=postgres;Password=your-password"
  }
}
```

## Running the backend

```bash
cd backend
dotnet restore
dotnet run
```

- API: <http://localhost:5000>
- Swagger UI: <http://localhost:5000/swagger>
- Uploaded photos: <http://localhost:5000/uploads/patients/{file}>

`Properties/launchSettings.json` pins the port to 5000 and sets `ASPNETCORE_ENVIRONMENT=Development`, which is what enables Swagger.

## Running the frontend

```bash
cd frontend
bun install     # or: npm install
bun run dev     # or: npm run dev
```

Open <http://localhost:5173/patients>.

The frontend talks to `http://localhost:5000` by default. Override it with an `.env` file in `frontend/`:

```bash
VITE_API_URL=http://localhost:5000
```

CORS in `Program.cs` allows the origins `http://localhost:5173` and `http://localhost:3000` with credentials, so cookie authentication works from the dev server.

## API endpoints (Phase 1)

| Method | Route                              | Description                          | Status         |
| ------ | ---------------------------------- | ------------------------------------ | -------------- |
| GET    | `/api/patients?page=1&limit=5`     | Paginated patient list               | ✅ implemented  |
| POST   | `/api/auth/login`                  | Staff login (cookie session)         | ✅ implemented |
| GET    | `/api/auth/me`                     | Current staff session                | ✅ implemented |
| POST   | `/api/patients`                    | Register a patient (multipart photo) | ✅ implemented |
| GET    | `/api/patients/{id}`               | Single patient                       | ✅ implemented |
| PUT    | `/api/patients/{id}`               | Update a patient                     | ✅ implemented |
| DELETE | `/api/patients/{id}`               | Delete a patient                     | ✅ implemented |
| GET    | `/api/patients/{id}/profile`       | Patient profile + radiology timeline | ✅ implemented (Phase 2) |
| POST   | `/api/patients/{id}/workflows`     | Add a radiology workflow stage       | ✅ implemented (Phase 2) |
| PUT    | `/api/workflows/{id}`              | Update a radiology workflow stage    | ✅ implemented (Phase 2) |

### Profile response (Phase 2)

`GET /api/patients/{id}/profile` returns `{ patient, workflows, timeline }`: the patient card, the radiology workflows ordered by `visit_date` descending, and one merged timeline (newest first) whose entries carry `itemType`, `referenceId`, `date`, `title`, `subtitle` and `details`. A session whose role is `Patient` may only open its own profile (`403` otherwise); `404` means the patient does not exist.

`POST /api/patients/{id}/workflows` and `PUT /api/workflows/{id}` accept `{ doctorId?, doctorName, stage, scanType, outcome, notes, visitDate }` (`visitDate` as `yyyy-MM-dd`) and reject anything outside the `stage`/`scan_type` CHECK constraints with `400`. Both endpoints answer `403` to a `Patient` role session.

### Paginated list response

```json
{
  "items": [
    {
      "patientId": 1,
      "fullName": "Nguyen Van An",
      "dateOfBirth": "1985-04-12",
      "contactInfo": "0901 234 567",
      "photoUrl": "/uploads/patients/abc.jpg"
    }
  ],
  "page": 1,
  "pageSize": 5,
  "totalCount": 7,
  "totalPages": 2
}
```

`page` defaults to `1`, `limit` defaults to `5` and is capped at `50`. Out-of-range page numbers clamp to the first/last page. Rows are ordered **newest first** (`patient_id` descending), so a patient registered a moment ago appears at the top of page 1.

## Team ownership (Phase 1)

| Member | Area                                                                                                  |
| ------ | ----------------------------------------------------------------------------------------------------- |
| 1      | Database schema/seed, `Staff` model, auth DTOs + validator, `AuthService`, `AuthController`, `LoginPage`, `authApi`, cookie auth, `[Authorize]` |
| 2      | Project setup: `Program.cs`, `DbContext`, `Patient` model, patient list DTOs, `IPatientService`/`PatientService` (pagination), `PatientsController` (GET), error middleware, `Navbar`, `Pagination`, `ProtectedRoute`, `PatientsListPage`, `patientApi.getPatients`, `App.jsx` |
| 3      | `CreatePatientDto` + validator, `IFileStorageService`/`FileStorageService`, create endpoint, `RegisterPatientPage`, `patientApi.createPatient` |
| 4      | `UpdatePatientDto` + validator, get-by-id and update endpoints, `EditPatientPage`, `patientApi.getPatientById`/`updatePatient` |
| 5      | Delete endpoint, `DeleteConfirmModal`, `patientApi.deletePatient` |

Every endpoint above is implemented in both the API and the React app; there are no stub files or `TODO` markers left in the codebase.

## Notes

- EF Core maps directly onto the existing snake_case PostgreSQL tables — the model configuration lives in `Data/RadiologyDbContext.cs`.
- `Middlewares/ErrorHandlingMiddleware.cs` converts unhandled exceptions into a consistent `{ statusCode, message, detail }` JSON response.
- Uploaded photos are image files stored outside the application publish folder in the operating system's `LocalApplicationData/RadiologyHis/patient-photos` directory. PostgreSQL stores only the file URL in `photo_path`. Set `PATIENT_PHOTO_PATH` on the backend to choose a durable volume path on a server/container; back up that folder along with the database. Photos are served at `/uploads/patients/...`.
- Patient create, update, and delete actions are recorded in `patient_audit_trail`, including staff ID, name, email, and timestamp, without patient data snapshots. Run `database/patient_audit.sql` for setup on databases that already have the earlier audit table. Authenticated clients can read a patient's history at `GET /api/patients/{id}/audit`.
