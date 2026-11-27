# DoneYet? deployment guide

This is the step-by-step for whoever runs the AWS and Apigee part. Follow it top to bottom. Each step ends with the **screenshot** the marker wants. Every AWS and Apigee screenshot must show the **account name (AWS) or Apigee login (top-right corner)**.

Time needed: about 2–3 hours the first time. Most of that is waiting for RDS.

---

## 0. What you are deploying

```
 Browser ──> MVC client (your laptop) ──HTTPS + x-apikey──> Apigee proxy /doneyet
                                                                 │ VerifyAPIKey, Quota
                                                                 ▼
                                               ECS Fargate task (API image from ECR) :8080
                                                                 │
                                                                 ▼
                                                    RDS PostgreSQL  (database "doneyet")
```

* **API** (`src/DoneYet.Api`): ASP.NET Core 10 Web API, EF Core + PostgreSQL, JWT sign-in, Swagger at `/swagger`.
* **Client** (`src/DoneYet.Client`): ASP.NET Core 10 MVC. Runs on a laptop and calls the API through `HttpClient`.
* On first start, the API **creates the tables and seeds demo data**: 12 users, 10 courses, 10 groups, 30 memberships, 14 assignments and 36 tasks. That covers the "at least 10 rows per table" rule with nothing to type.
* Every demo account uses the password `Password123!`. Student: `cem@doneyet.dev`. Instructor: `priya.raman@doneyet.dev`.

## 1. Install once

| Tool | Why | Check |
|---|---|---|
| .NET 10 SDK | build/run API and client (.NET 8 support ended 10 Nov 2026) | `dotnet --version` → 10.x |
| Docker Desktop | build the image, local demo | `docker version` |
| AWS CLI v2 | push to ECR, optional CLI steps | `aws --version` |
| Postman | test all endpoints, screenshots | |
| Visual Studio 2022 17.14+/2026, or VS Code / Rider | optional, open `DoneYet.sln` | |

> **Before anything else: build it.** Run `dotnet build DoneYet.sln` from the repo root. The code was written and checked in an environment where NuGet was blocked. The client, the JSON Patch logic and the API contract were tested there, but the API's NuGet packages were not restored. If the build reports an error, fix it now, before AWS is involved.

## 2. Local demo first (also what you show on presentation day)

```bash
docker compose up --build
```

* Client: http://localhost:5090 → sign in as `cem@doneyet.dev` / `Password123!`
* API + Swagger: http://localhost:5080/swagger
* Reset the data: `docker compose down -v`, then `up` again

Without Docker: start PostgreSQL on 5432 (user and password `postgres`), then in two terminals run `dotnet run --project src/DoneYet.Api` and `dotnet run --project src/DoneYet.Client`.

Run the Postman collection against it (step 5) once. If it is all green locally, any problem on AWS is a configuration problem, not a code problem.

## 3. RDS PostgreSQL (data in the cloud) → marking 2.1

1. Console → **RDS → Create database** → Standard create → **PostgreSQL** (16 or 17) → template **Free tier** (or Sandbox).
2. DB instance identifier `doneyet-db`. Master username `postgres`, and pick a password (write it down).
3. Instance `db.t4g.micro` or `db.t3.micro`, 20 GB gp3, **no** Multi-AZ, **no** storage autoscaling.
4. Connectivity: default VPC. **Public access: Yes**, so you can open it from pgAdmin for the screenshot. Create a new security group `doneyet-rds-sg`.
5. Additional configuration → **Initial database name: `doneyet`**. Turn off automated backups and Performance Insights to save cost.
6. Create. It takes about 10 minutes. Copy the **Endpoint** from the Connectivity tab.
7. Edit `doneyet-rds-sg` inbound rules and add **PostgreSQL 5432** from:
   * **My IP** (for pgAdmin)
   * the ECS security group you create in step 6 (`doneyet-api-sg`). Come back and add it then. Choosing "Anywhere" works for a demo, but it is not good practice.

The API connects with `SSL Mode=Require`, which RDS needs by default.

**Screenshots (after step 6, once the API has started and seeded):**
* RDS console showing `doneyet-db` Available (account name visible).
* pgAdmin/DBeaver connected to the RDS endpoint, running for each table:
  `select count(*) from users;`, `courses`, `study_groups`, `group_members`, `assignments`, `tasks`. Each must be ≥ 10. Or run this single query:
  ```sql
  select 'users' t, count(*) from users union all select 'courses', count(*) from courses
  union all select 'study_groups', count(*) from study_groups union all select 'group_members', count(*) from group_members
  union all select 'assignments', count(*) from assignments union all select 'tasks', count(*) from tasks;
  ```

## 4. Push the image to ECR → marking 2.9

From the repo root, with AWS CLI signed in and Docker running:

```bash
# macOS / Linux / Git Bash
AWS_REGION=us-east-1 ./deploy/aws/push-to-ecr.sh
```
```powershell
# Windows PowerShell
.\deploy\aws\push-to-ecr.ps1 -Region us-east-1
```

The script creates the `doneyet-api` repository if needed, logs Docker in, builds with `--platform linux/amd64` and pushes `:latest`.

> On an **Apple Silicon Mac**, the `--platform linux/amd64` flag is mandatory. Without it the task dies on Fargate with `exec format error`. The script already sets it.

**Screenshot:** ECR → Repositories → `doneyet-api` → the `latest` image with its digest and push time.

## 5. Postman collection (proves the six methods)

Import `deploy/postman/DoneYet.postman_collection.json` and the three environments in `deploy/postman/`.

* Folder **0. Auth** signs in and stores the token. Run it first. The Collection Runner runs everything in order.
* Folders **1–4** each run POST → GET all → GET by id → PUT → PATCH → DELETE on Courses, Groups, Assignments and Tasks, with tests.
* PATCH bodies are JSON Patch (RFC 6902), sent as `application/json-patch+json`:
  `[ { "op": "replace", "path": "/status", "value": "Completed" } ]`

## 6. ECS Fargate: run ONE task → marking 2.10

**a. Log group** (the default execution role cannot create it):
```bash
aws logs create-log-group --log-group-name /ecs/doneyet-api --region us-east-1
```

**b. Task execution role.** IAM → Roles → check that `ecsTaskExecutionRole` exists with the policy `AmazonECSTaskExecutionRolePolicy`. If it doesn't, the ECS console creates it the first time you make a task definition.

**c. Task definition (the .json file the marker wants)**
Open `deploy/aws/task-definition.json` and replace:

| Placeholder | Value |
|---|---|
| `<ACCOUNT_ID>` (twice) | 12-digit account id |
| `<REGION>` (twice) | e.g. `us-east-1` |
| `<RDS_ENDPOINT>` | from step 3 |
| `<RDS_USER>` / `<RDS_PASSWORD>` | from step 3 |
| `<AT_LEAST_32_RANDOM_CHARACTERS>` | any long random string (JWT signing key) |

Then go to ECS → **Task definitions → Create new task definition with JSON** → paste → Create.
(CLI: `aws ecs register-task-definition --cli-input-json file://deploy/aws/task-definition.json`.)

> The DB password sits in plain text in the task definition. That is fine for a course demo you delete afterwards. A real setup would use `secrets` with Secrets Manager or SSM Parameter Store. Say this in the report: markers like seeing that you know.

**d. Cluster:** ECS → Clusters → Create → name `doneyet-cluster` → **AWS Fargate (serverless)** only.

**e. Security group for the task:** EC2 → Security groups → Create `doneyet-api-sg` in the default VPC, inbound **Custom TCP 8080** from `0.0.0.0/0` (Apigee has to reach it). Then go back to step 3.7 and allow this SG into RDS.

**f. Run ONE task (not a service):** Cluster → **Tasks** tab → **Run new task**:
* Compute: Launch type **FARGATE**
* Deployment configuration: Application type **Task** (not Service), family `doneyet-api`, desired tasks **1**
* Networking: default VPC, a **public** subnet, security group `doneyet-api-sg`, **Public IP: ON**

Wait for **RUNNING**. Open the task → copy its **Public IP**. Check the **Logs** tab: you should see `Database schema created.`

**g. Prove it works:** open `http://<PUBLIC_IP>:8080/health` and `http://<PUBLIC_IP>:8080/swagger`. In Postman, pick the environment **DoneYet - ECS task directly**, set `baseUrl` to `http://<PUBLIC_IP>:8080`, and run the collection.

**Screenshots:**
* Task definition JSON tab (ECS → Task definitions → doneyet-api → revision → JSON).
* Cluster → Tasks showing **1 task RUNNING** (launch type FARGATE).
* Postman results against the ECS IP: every folder green, so all 6 methods work on all controllers. Also take one or two single-request screenshots (e.g. PATCH, DELETE).
* (Nice to have) CloudWatch log lines from the task.

> The public IP **changes every time you start a new task**. If you restart it, update the Apigee target (step 7.1).

## 7. Apigee → marking 2.11 to 2.13

Everything is in **Google Cloud console → Apigee**. The Classic Apigee UI has been shut down, and the integrated portal admin moved into the Cloud console. If you still need an org, create an **evaluation organization** first. It is free for 60 days.

### 7.1 Proxy (shows the target endpoint) → 2.11
Option A, fast: import the ready-made bundle.
1. Edit `deploy/apigee/apiproxy/targets/default.xml` and replace `ECS_TASK_PUBLIC_IP` with the task IP.
2. Zip the **`apiproxy` folder itself**, so the zip contains `apiproxy/...` at its root: `deploy/apigee/DoneYet-API_bundle.zip` is pre-built, so re-zip after editing.
   * macOS/Linux: `cd deploy/apigee && zip -r DoneYet-API_bundle.zip apiproxy`
   * Windows: right-click `apiproxy` → Send to → Compressed folder
3. Apigee → **Proxy development → API proxies → Upload bundle** (or Create → Upload) → choose the zip → name `DoneYet-API`.
4. **Deploy** to your environment (e.g. `eval`).

Option B, manual (shows more for the presentation): Create → **Reverse proxy** → name `DoneYet-API`, base path `/doneyet`, target `http://<PUBLIC_IP>:8080` → Create → Deploy. Then add the policies in 7.4.

Test: `https://<your-env-group-hostname>/doneyet/health` should give **401** (no key yet).

**Screenshot:** the proxy's Develop/Overview page showing the **Target endpoint URL** `http://<IP>:8080`, with the Apigee login visible.

### 7.2 API product → 2.12
Apigee → **Distribution → API products → Create**
* Name `DoneYet-Product`, display name `DoneYet? API`, access **Public**, environment `eval`
* Operations: add **API proxy `DoneYet-API`**, path `/**`, methods **GET, POST, PUT, PATCH, DELETE**
* Quota (optional, matches the proposal's rate limiting): `1000` per `1 minute`
* Save. **Screenshot.**

### 7.3 Three developers + one app → 2.13 and the "App registered" item
Apigee → **Distribution → Developers → Create** three times. Use your three team members (first name, last name, email, username).
Apigee → **Distribution → Apps → Create** → name `DoneYet-Client`, developer = one of you, product = `DoneYet-Product` → Create.
Open the app → copy the **Key** (consumer key). The client and Postman use this.

**Screenshots:** the developers list with 3 developers; the app page showing its product and key (you can blur half of the key).

### 7.4 Verify API Key policy → 2.12 ("Verify API key", worth 3 marks)
If you used the bundle, it is already there. Proxy → **Develop** shows `Verify-API-Key` in the PreFlow, reading `request.header.x-apikey`.
If you built the proxy manually: Develop → Policies **+** → **Verify API Key** → name `Verify-API-Key` → set `<APIKey ref="request.header.x-apikey"/>` → attach it to **Proxy endpoint default → PreFlow → Request**. Add **Assign Message** `Remove-API-Key` after it (removes the header before calling ECS) and, optionally, **Quota** with the XML from `deploy/apigee/apiproxy/policies/Quota-Per-App.xml`. Save → Deploy.

**Screenshots (both are required):**
1. Postman, environment **DoneYet - through Apigee** with `apiKey` **empty** → any request → **401** `Failed to resolve API Key variable request.header.x-apikey`.
2. Same request with the real key → **200** with data.
   (Optional third: a wrong key → 401 `Invalid ApiKey`.)
3. The proxy's Develop view with the Verify-API-Key policy in the flow.

### 7.5 Developer portal → 2.13 (portal), "available for everyone"
1. Get the OpenAPI spec: download `http://<PUBLIC_IP>:8080/swagger/v1/swagger.json`. Edit it and add the Apigee URL as the server:
   ```json
   "servers": [ { "url": "https://<your-env-group-hostname>/doneyet" } ],
   ```
   Then add an API key scheme so the portal asks for it. Under `components.securitySchemes`, next to `Bearer`, add:
   ```json
   "ApiKey": { "type": "apiKey", "in": "header", "name": "x-apikey" }
   ```
2. Apigee → **Distribution → Portals → Create** → name `DoneYet Developer Portal`.
3. In the portal → **API catalog → +** → choose `DoneYet-Product` → **Published**, audience/visibility **Public (visible to anyone)** → spec source: upload the edited `swagger.json` → Save.
4. Open **View portal** in a private browser window. If you can see the API docs without signing in, it is public.

**Screenshots:** the portal list in Apigee (login visible), the live portal home page, and the DoneYet API documentation page in a signed-out window.

> "Try this API" inside the portal needs CORS on the proxy. The marker does not ask for it, so skip it unless you have spare time.

### 7.6 Point the client at Apigee
Run the client with the Apigee URL and key. In Visual Studio, pick the launch profile **"Client (through Apigee)"** and fill in its two values. From a terminal:

```bash
# macOS / Linux
Api__BaseUrl="https://<your-env-group-hostname>/doneyet/" Api__ApiKey="<consumer key>" dotnet run --project src/DoneYet.Client
```
```powershell
# Windows PowerShell
$env:Api__BaseUrl="https://<your-env-group-hostname>/doneyet/"; $env:Api__ApiKey="<consumer key>"; dotnet run --project src/DoneYet.Client
```

Keep the trailing `/` in the base URL. The client sends the key as the `x-apikey` header on every call (`Program.cs`, `AddHttpClient<DoneYetApi>`). If the key is missing or wrong, the sign-in page says the gateway refused the request.

## 8. Using the client in the demo (marking 2.14: 18 marks)

Sign in as `cem@doneyet.dev`. Open **"Recent API calls from this client"** at the bottom of any page. It lists every request the client just sent (verb, path, status, ms). Walk through:

| Controller | GET all | GET by id | POST | PUT | PATCH | DELETE |
|---|---|---|---|---|---|---|
| Courses | Courses page | click a course | Add course | Edit course | "Change instructor" on the course page | Delete course |
| Groups | Groups page | click a group | Start a group | Edit group | "Save note" on the group page | Delete group |
| Assignments | Assignments page, Today | click an assignment | Add assignment | Edit assignment | click the big stamp (Not yet → On it → Done) | Delete assignment |
| Tasks | "Your tasks" on Today, assignment page | Edit (loads the task by id) | Add task (assignment page) | Edit → Save task | click a task's stamp | Edit → Delete task |

Courses can only be edited and deleted by whoever created them. So add a new course during the demo and then edit, patch and delete that one. Groups need their owner: Cem owns "Group 4: DoneYet?" and "Northstar Museum".

## 9. Screenshot checklist (put these in the report)

- [ ] 2.1 RDS instance + row counts ≥ 10 for all six tables
- [ ] 2.9 ECR repository with the image
- [ ] 2.10.1 Task definition JSON
- [ ] 2.10.2 One task RUNNING (launch type Fargate, not a service)
- [ ] 2.10.3 Postman run against the task IP: 6 methods × 4 controllers green
- [ ] 2.11 Apigee proxy with target endpoint
- [ ] 2.12 API product
- [ ] 2.13 Three developers
- [ ] App registered (with product)
- [ ] 2.12 Verify API Key policy in the flow + 401 without key + 200 with key
- [ ] 2.13 Portal (public)
- [ ] 2.14 Client: code screenshot of `HttpClient` + `x-apikey` (`Program.cs`) and the UI calling all six methods

Account name / Apigee login must be visible top-right in every cloud screenshot.

## 10. Clean up right after the screenshots (required by the assignment)

1. ECS → cluster → Tasks → **Stop** the task. Then **Delete cluster**.
2. RDS → `doneyet-db` → Actions → **Delete** (no final snapshot, uncheck "retain automated backups").
3. ECR → delete the `doneyet-api` repository (or at least its images).
4. CloudWatch → Log groups → delete `/ecs/doneyet-api`.
5. EC2 → Security groups → delete `doneyet-api-sg` and `doneyet-rds-sg` (once nothing uses them).
6. Apigee eval org: undeploy the proxy. The eval org expires by itself, so delete the portal if you want a clean slate.
7. Billing → check that nothing is still running tomorrow.

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| Task stops at once, `exec format error` | image built on ARM | rebuild with `--platform linux/amd64` (the script does this) |
| Task stops, `ResourceInitializationError ... log group does not exist` | log group missing | step 6a |
| Task stops, `CannotPullContainerError` | wrong image URI or no internet for the task | check the URI; the task needs **Public IP ON** in a public subnet |
| Logs: `Database not ready (attempt n/10)` then exits | RDS SG doesn't allow the task, wrong endpoint or password | step 3.7; check the connection string |
| Logs: `no pg_hba.conf entry ... no encryption` | SSL off | keep `SSL Mode=Require` in the connection string |
| Logs: `Jwt:Key must be set and at least 32 characters` | key too short | longer `Jwt__Key` |
| `/health` times out from your browser | task SG has no inbound 8080 | step 6e |
| Apigee returns 503 / `NoActiveTargets` | target IP is stale | new task = new IP → update target, redeploy |
| Apigee 401 even with the key | key sent wrong, or app not approved, or product doesn't include the proxy | header must be `x-apikey`; check the app's product status is Approved |
| Client says "session ended" after a while | JWT expired (8 h) | sign in again |
| Want a fresh database | | local: `docker compose down -v`; RDS: `drop schema public cascade; create schema public;` then restart the task |
