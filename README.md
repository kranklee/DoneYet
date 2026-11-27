# DoneYet?

Assignment and task tracking for student project groups. COMP306 API Engineering team project, Group 4 (Shakowath Shakib, Cem Besli, Emily Kotsis-Wilder).

* `src/DoneYet.Api`: ASP.NET Core 10 REST API, EF Core + PostgreSQL, JWT, Swagger. Containerised for ECS Fargate.
* `src/DoneYet.Client`: ASP.NET Core 10 MVC client that consumes the API through `HttpClient` (directly or through Apigee).
* `deploy/`: ECS task definition, ECR push scripts, importable Apigee proxy bundle, Postman collection + environments.
* `docs/`: architecture and data model, ready to paste into the report.
* **[DEPLOY-GUIDE.md](DEPLOY-GUIDE.md)**: AWS + Apigee, step by step, with the screenshot list.

## Run it

```bash
docker compose up --build
```
Client http://localhost:5090 (sign in as `cem@doneyet.dev` / `Password123!`). Swagger http://localhost:5080/swagger.

Without Docker: PostgreSQL on localhost:5432 (postgres/postgres), then
`dotnet run --project src/DoneYet.Api` and `dotnet run --project src/DoneYet.Client`.
The API creates the schema and seeds demo data on first start.

Demo accounts (all `Password123!`): students `cem@`, `emily@`, `shakib@doneyet.dev`. Instructor `priya.raman@doneyet.dev`.

## Where each marking item lives

| Marking item | Where |
|---|---|
| 2.1 Data in cloud, ≥10 rows/table | `Data/DbSeeder.cs` (12 users, 10 courses, 10 groups, 30 members, 14 assignments, 36 tasks); RDS steps in DEPLOY-GUIDE §3 |
| 2.2 Repository pattern | `Repositories/` (`IRepository<T>` + `Repository<T>` base, one interface + class per aggregate) |
| 2.3 ≥3 DTOs per controller + AutoMapper profile | `Dtos/<Resource>/` (Read, Create, Update, Patch = 4 each), `Mapping/MappingProfile.cs` |
| 2.4–2.8 GET all / GET by id / POST / PUT / PATCH / DELETE | `Controllers/CoursesController.cs`, `GroupsController.cs`, `AssignmentsController.cs`, `TasksController.cs` (4 controllers × 6) |
| 2.9 Container image → ECR | `src/DoneYet.Api/Dockerfile`, `deploy/aws/push-to-ecr.sh|.ps1` |
| 2.10 ECS Fargate task definition, one task | `deploy/aws/task-definition.json`, DEPLOY-GUIDE §6 |
| 2.11–2.13 Apigee proxy, product, developers, Verify API Key, portal | `deploy/apigee/apiproxy/` (import as bundle), DEPLOY-GUIDE §7 |
| 2.14.1 HttpClient + API key | `DoneYet.Client/Program.cs` (`AddHttpClient<DoneYetApi>`, `x-apikey` default header), `Services/DoneYetApi.cs` |
| 2.14.2 Client invokes all 6 methods | `DoneYet.Client/Controllers/*` (table in DEPLOY-GUIDE §8); footer "Recent API calls" shows them live |
| 3.3 Architecture / 3.3 Data model | `docs/ARCHITECTURE.md`, `docs/DATA-MODEL.md` |

## API at a glance

Base path `/api/v1`. All endpoints except `auth/login`, `auth/register` and `/health` need `Authorization: Bearer <token>`.

| Resource | GET all | GET by id | POST | PUT | PATCH | DELETE |
|---|---|---|---|---|---|---|
| `courses` | ✓ `?term=` | ✓ | ✓ 201 | ✓ (creator) | ✓ (creator) | ✓ 204, 409 if groups exist |
| `groups` | ✓ `?courseId=` | ✓ | ✓ 201 | ✓ (owner) | ✓ (owner) | ✓ 204 |
| `assignments` | ✓ `?groupId=&status=` | ✓ | ✓ 201 | ✓ (member) | ✓ (member) | ✓ 204 |
| `tasks` | ✓ `?assignmentId=&assigneeId=&status=&mine=` | ✓ | ✓ 201 | ✓ (member) | ✓ (member) | ✓ 204 |
| `groups/{id}/members` | | | ✓ add | | | ✓ remove / leave |
| `users` | ✓ `?search=&role=` | ✓ | | | | |
| `auth` | | `me` | `login`, `register` | | | |

PATCH takes a JSON Patch array (`application/json-patch+json`):
```json
[ { "op": "replace", "path": "/status", "value": "Completed" } ]
```
Errors are RFC 7807 `application/problem+json` (`title`, `detail`, and `errors` for validation).

## Decisions worth knowing (and mentioning in the report)

* **Access rules live in the API, not the client.** Students see only their groups' work. Instructors see groups in courses they teach (read-only). Only owners manage a group. Anything you can't see returns 404, not 403, so ids don't leak.
* **Self-registration creates students only.** Instructors are provisioned, so nobody can make themselves an instructor and read every group.
* **JSON Patch is applied by a small in-house applier** (`Services/JsonPatchApplier.cs`) instead of `Microsoft.AspNetCore.JsonPatch`. The targets are flat DTOs. Doing it ourselves gives case-insensitive paths, enum names, clear error messages and atomic application, without switching MVC to Newtonsoft.
* **AutoMapper is pinned to 14.0.0**, the last MIT release. 15+ needs a licence key (free for students). The known 14.x issue concerns deeply self-referencing object graphs; our DTOs are flat.
* **`EnsureCreated` instead of migrations.** One less step against an empty RDS database. Trade-off: no schema evolution. For a longer-lived system, switch to `dotnet ef migrations`.
* **UTC everywhere in the API**, converted to `Display:TimeZone` (America/Toronto) only in the client. Npgsql rejects non-UTC `DateTime` values, so `AppDbContext` normalises them.
* **Secrets** (DB password, JWT key) are plain environment variables in the task definition for the demo. Production would use Secrets Manager.

## Testing done before handing over

* Client: built and run end to end against a contract mock of the API. A browser script signed in and drove every screen, and the API log showed **all six methods on all four resources** (`POST 201`, `GET`, `GET/{id}`, `PUT 200`, `PATCH 200`, `DELETE 204`, plus 404/409/401 paths).
* Postman collection: 35 requests / 45 assertions green against the mock.
* JSON Patch applier: 12 unit checks (replace, remove, test, bad enum, unknown path, type mismatch, empty patch…).
* API: compiled against stand-ins of the EF Core/AutoMapper/JwtBearer/Swashbuckle APIs, because NuGet was unreachable in the build environment. **Run `dotnet build` and `docker compose up` first** to confirm against the real packages.
