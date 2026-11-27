# Architecture

## Deployment view

![Deployment view](architecture-deployment.png)

```mermaid
flowchart LR
    U([Student / Instructor<br/>browser]) --> C[MVC client<br/>ASP.NET Core 10<br/>laptop :5090]
    C -- "HTTPS<br/>x-apikey + Bearer JWT" --> G{{Google Apigee<br/>proxy /doneyet}}
    G -- "VerifyAPIKey<br/>Quota per app<br/>strip x-apikey" --> T
    subgraph AWS
      R[(Amazon ECR<br/>doneyet-api:latest)] -. image .-> T
      T[ECS Fargate task<br/>DoneYet.Api :8080] -- "Npgsql, SSL" --> D[(Amazon RDS<br/>PostgreSQL<br/>db: doneyet)]
      T -. logs .-> L[CloudWatch Logs<br/>/ecs/doneyet-api]
    end
    P[Apigee developer portal<br/>OpenAPI docs] -. publishes .-> G
```

On presentation day the same three parts run locally with `docker compose` (client, API, PostgreSQL). Only the URLs change.

## API internals

![API internals](architecture-api.png)

```mermaid
flowchart TB
    H[HTTP request] --> A[JWT bearer auth]
    A --> CT[Controller<br/>validation, access rules,<br/>status codes]
    CT -- "DTOs in / out" --> M[AutoMapper profile]
    CT --> RP[Repositories<br/>ICourseRepository, IGroupRepository,<br/>IAssignmentRepository, ITaskRepository, IUserRepository]
    RP --> EF[AppDbContext<br/>EF Core + Npgsql]
    EF --> DB[(PostgreSQL)]
    CT --> JP[JsonPatchApplier<br/>RFC 6902 on Patch DTOs]
```

| Layer | Responsibility | Files |
|---|---|---|
| Controllers | HTTP shape: routes, status codes, problem+json, access checks | `Controllers/*.cs`, `ApiControllerBase.cs` (`Access` rules) |
| DTOs | The public contract; never expose entities | `Dtos/*` |
| Mapping | Entity ↔ DTO in one place | `Mapping/MappingProfile.cs` |
| Repositories | All EF queries, including "what can this user see" filters | `Repositories/*.cs` |
| Data | Schema, UTC normalisation, seeding | `Data/AppDbContext.cs`, `DbSeeder.cs`, `DbInitializer.cs` |
| Services | Current user from the JWT, token issuing, JSON Patch | `Services/*.cs` |

## Request walk-through: clicking a task's stamp

1. The browser POSTs `/tasks/14/status` to the MVC client (anti-forgery token included).
2. `TasksController.Status` calls `DoneYetApi.PatchTaskAsync(14, replace /status InProgress)`.
3. The typed `HttpClient` adds `x-apikey` (default header) and `Authorization: Bearer …` (`BearerTokenHandler`). `WireLogHandler` records the call.
4. Apigee checks the key and the quota, removes the key and forwards to ECS.
5. The API validates the JWT. `TasksController.Patch` loads the task with its group, checks membership, copies the task into a `TaskPatchDto`, applies the patch, validates it, maps it back and saves. It returns `200` with the updated `TaskReadDto`.
6. The client redirects back to the page. The stamp re-renders and plays its "thunk" once.

## Security model

| Concern | How |
|---|---|
| Who is calling (app) | Apigee API key per registered app (`VerifyAPIKey`) |
| Who is calling (person) | JWT (HS256, 8 h) from `/api/v1/auth/login`; passwords hashed with ASP.NET Core Identity's PBKDF2 `PasswordHasher` |
| What they may see | Repository filters: membership, or instructor of the course |
| What they may change | Controller checks: group owner (group, members), group member (assignments, tasks), creator (courses) |
| Abuse | Apigee quota per app (from the API product) |
| Secrets | Environment variables (demo); Secrets Manager recommended |
