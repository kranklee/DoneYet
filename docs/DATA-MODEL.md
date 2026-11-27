# Data model

![ER diagram](er-diagram.png)

Mermaid source (renders on GitHub):

```mermaid
erDiagram
    users ||--o{ group_members : "is in"
    study_groups ||--o{ group_members : "has"
    users ||--o{ study_groups : "owns"
    courses ||--o{ study_groups : "has"
    users |o--o{ courses : "teaches"
    users ||--o{ courses : "created"
    study_groups ||--o{ assignments : "has"
    assignments ||--o{ tasks : "split into"
    users |o--o{ tasks : "assigned"

    users {
        int Id PK
        varchar FullName
        varchar Email UK
        text PasswordHash
        varchar Role "Student | Instructor"
        timestamptz CreatedAt
    }
    courses {
        int Id PK
        varchar Code "unique with Term"
        varchar Title
        varchar Term
        int InstructorId FK "nullable, SET NULL"
        int CreatedById FK
        timestamptz CreatedAt
    }
    study_groups {
        int Id PK
        varchar Name
        varchar Description
        int CourseId FK "RESTRICT"
        int OwnerId FK
        timestamptz CreatedAt
    }
    group_members {
        int GroupId PK, FK "CASCADE"
        int UserId PK, FK "CASCADE"
        timestamptz JoinedAt
    }
    assignments {
        int Id PK
        varchar Title
        varchar Description
        timestamptz DueAt "indexed"
        varchar Status "ToDo | InProgress | Completed"
        int GroupId FK "CASCADE"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
    tasks {
        int Id PK
        varchar Title
        varchar Notes
        varchar Status
        timestamptz DueAt "nullable"
        int AssignmentId FK "CASCADE"
        int AssigneeId FK "nullable, SET NULL"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
```

## Rules the schema enforces

* A course code is unique per term (`COMP306` + `Fall 2026`).
* A course with groups cannot be deleted (RESTRICT): the API answers 409.
* Deleting a group deletes its memberships, assignments and their tasks (CASCADE).
* Removing a member unassigns their tasks in that group (done in the API, so the tasks are not lost).
* A task's assignee must be a member of the assignment's group (API rule).
* Enums are stored as text (`InProgress`, not `1`), so the database reads clearly in screenshots.
* All timestamps are `timestamp with time zone`, stored in UTC.

## Seed data (created on first start)

| Table | Rows | Notes |
|---|---|---|
| users | 12 | 3 instructors, 9 students (the team + 6 classmates); password `Password123!` |
| courses | 10 | Fall 2026, each with an instructor |
| study_groups | 10 | one per course, 3 members each |
| group_members | 30 | |
| assignments | 14 | due dates relative to "today": some late, some this week, some later |
| tasks | 36 | mix of To do / In progress / Completed |

Sample rows:

| assignments.Title | Group | Due | Status |
|---|---|---|---|
| Team project: API + client | Group 4: DoneYet? | today + 6 | InProgress |
| Project report | Group 4: DoneYet? | today + 9 | ToDo |
| Sprint 3 review | Northstar Museum | today + 2 | InProgress |
| Lab 6: cron + logrotate | Shell Shock | today − 2 | InProgress (late) |

| tasks.Title | Assignee | Status |
|---|---|---|
| Entities, DbContext and seed data | Cem Besli | Completed |
| Controllers: all six verbs | Shakowath Shakib | InProgress |
| MVC client screens | Emily Kotsis-Wilder | InProgress |
| Developer portal page | (nobody) | ToDo |
