using DoneYet.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DoneYet.Api.Data;

public static class DbSeeder
{
    public const string DemoPassword = "Password123!";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        var now = DateTime.UtcNow;
        var today = now.Date;
        // 23:59 in Toronto during winter (EST = UTC-5) is 04:59 UTC the next day.
        DateTime DueIn(int days) => today.AddDays(days + 1).AddHours(4).AddMinutes(59);

        // ---------- Users (3 instructors, 9 students) ----------
        User Make(string name, string email, UserRole role) => new()
        {
            FullName = name,
            Email = email,
            Role = role,
            CreatedAt = now
        };

        var raman   = Make("Dr. Priya Raman", "priya.raman@doneyet.dev", UserRole.Instructor);
        var tremblay = Make("Marc Tremblay", "marc.tremblay@doneyet.dev", UserRole.Instructor);
        var okafor  = Make("Dr. Helen Okafor", "helen.okafor@doneyet.dev", UserRole.Instructor);

        var cem     = Make("Cem Besli", "cem@doneyet.dev", UserRole.Student);
        var emily   = Make("Emily Kotsis-Wilder", "emily@doneyet.dev", UserRole.Student);
        var shakib  = Make("Shakowath Shakib", "shakib@doneyet.dev", UserRole.Student);
        var liam    = Make("Liam Chen", "liam.chen@doneyet.dev", UserRole.Student);
        var sofia   = Make("Sofia Rossi", "sofia.rossi@doneyet.dev", UserRole.Student);
        var arjun   = Make("Arjun Patel", "arjun.patel@doneyet.dev", UserRole.Student);
        var noor    = Make("Noor Haddad", "noor.haddad@doneyet.dev", UserRole.Student);
        var mateo   = Make("Mateo Alvarez", "mateo.alvarez@doneyet.dev", UserRole.Student);
        var hana    = Make("Hana Sato", "hana.sato@doneyet.dev", UserRole.Student);

        var users = new[] { raman, tremblay, okafor, cem, emily, shakib, liam, sofia, arjun, noor, mateo, hana };

        // Hashing is deliberately slow (PBKDF2), and every demo account shares one password, so hash once.
        var sharedHash = hasher.HashPassword(cem, DemoPassword);
        foreach (var user in users) user.PasswordHash = sharedHash;

        db.Users.AddRange(users);
        await db.SaveChangesAsync(ct);

        // ---------- Courses ----------
        Course C(string code, string title, User instructor) => new()
        {
            Code = code, Title = title, Term = "Fall 2026",
            InstructorId = instructor.Id, CreatedById = instructor.Id, CreatedAt = now
        };

        var comp306 = C("COMP306", "API Engineering", raman);
        var comp313 = C("COMP313", "Software Development Project", tremblay);
        var comp308 = C("COMP308", "Emerging Technologies", okafor);
        var comp303 = C("COMP303", "Data Structures and Algorithms", okafor);
        var comp311 = C("COMP311", "Software Testing and Quality Assurance", tremblay);
        var comp304 = C("COMP304", "Mobile Apps Development", raman);
        var comp301 = C("COMP301", "Unix/Linux Operating Systems", okafor);
        var comp312 = C("COMP312", "Open Source Development", raman);
        var comp246 = C("COMP246", "Software Design", tremblay);
        var comp321 = C("COMP321", "Cloud Native Development", raman);

        db.Courses.AddRange(comp306, comp313, comp308, comp303, comp311, comp304, comp301, comp312, comp246, comp321);
        await db.SaveChangesAsync(ct);

        // ---------- Groups (3 members each) ----------
        Group G(string name, string description, Course course, User owner, params User[] others)
        {
            var group = new Group { Name = name, Description = description, CourseId = course.Id, OwnerId = owner.Id, CreatedAt = now };
            group.Members.Add(new GroupMember { UserId = owner.Id, JoinedAt = now });
            foreach (var u in others) group.Members.Add(new GroupMember { UserId = u.Id, JoinedAt = now });
            return group;
        }

        var gDoneYet  = G("Group 4: DoneYet?", "API project. Standups Tuesday 6pm on Discord.", comp306, cem, emily, shakib);
        var gMuseum   = G("Northstar Museum", "Capstone web platform for a local museum.", comp313, cem, liam, sofia);
        var gRag      = G("Retrieval Rats", "RAG prototype for course Q&A.", comp308, emily, cem, arjun);
        var gGraphs   = G("Graph Gang", "Weekly DSA problem sets.", comp303, shakib, noor, mateo);
        var gTesters  = G("Red/Green", "Test plan and automation suite.", comp311, liam, hana, emily);
        var gMobile   = G("Pocket Planner", "Android timetable app.", comp304, sofia, arjun, cem);
        var gShell    = G("Shell Shock", "Bash scripting labs.", comp301, noor, shakib, hana);
        var gOss      = G("Patch Notes", "First contributions to an open-source project.", comp312, mateo, liam, sofia);
        var gDesign   = G("UML or Nothing", "Design patterns case study.", comp246, arjun, noor, mateo);
        var gCloud    = G("Twelve Factors", "Containerised microservice on ECS.", comp321, hana, emily, shakib);

        db.Groups.AddRange(gDoneYet, gMuseum, gRag, gGraphs, gTesters, gMobile, gShell, gOss, gDesign, gCloud);
        await db.SaveChangesAsync(ct);

        // ---------- Assignments ----------
        Assignment A(Group group, string title, string description, int dueInDays, WorkStatus status) => new()
        {
            GroupId = group.Id, Title = title, Description = description,
            DueAt = DueIn(dueInDays), Status = status, CreatedAt = now.AddDays(-14), UpdatedAt = now
        };

        var aApi      = A(gDoneYet, "Team project: API + client", "Three controllers, six verbs each, ECS + Apigee screenshots, live demo.", 6, WorkStatus.InProgress);
        var aReport   = A(gDoneYet, "Project report", "Architecture, ER diagram, lessons learnt.", 9, WorkStatus.ToDo);
        var aSprint   = A(gMuseum, "Sprint 3 review", "Demo ticketing flow and collect feedback.", 2, WorkStatus.InProgress);
        var aMuseumDb = A(gMuseum, "Database design doc", "ERD and migration plan for exhibits.", -1, WorkStatus.Completed);
        var aRag      = A(gRag, "RAG prototype demo", "Answer questions over the course outline PDF.", 4, WorkStatus.InProgress);
        var aGraphs   = A(gGraphs, "Problem set 7: shortest paths", "Dijkstra, Bellman-Ford, complexity write-up.", 1, WorkStatus.InProgress);
        var aTests    = A(gTesters, "Test plan v1", "Scope, risks, entry/exit criteria.", 5, WorkStatus.ToDo);
        var aMobile   = A(gMobile, "Lab 4: Room database", "Persist timetable entries offline.", 3, WorkStatus.ToDo);
        var aShell    = A(gShell, "Lab 6: cron + logrotate", "Scheduled backups with rotation.", -2, WorkStatus.InProgress);
        var aOss      = A(gOss, "First pull request", "Find a good-first-issue and get it merged.", 12, WorkStatus.ToDo);
        var aDesign   = A(gDesign, "Observer pattern case study", "Diagram plus a short essay.", 7, WorkStatus.ToDo);
        var aCloud    = A(gCloud, "Deploy to ECS", "Fargate task, health check, logs in CloudWatch.", 8, WorkStatus.InProgress);
        var aCloud2   = A(gCloud, "Cost report", "Estimate monthly cost and teardown checklist.", 14, WorkStatus.ToDo);
        var aRag2     = A(gRag, "Literature notes", "Three papers on retrieval quality.", -5, WorkStatus.Completed);

        db.Assignments.AddRange(aApi, aReport, aSprint, aMuseumDb, aRag, aGraphs, aTests, aMobile, aShell, aOss, aDesign, aCloud, aCloud2, aRag2);
        await db.SaveChangesAsync(ct);

        // ---------- Tasks ----------
        TaskItem T(Assignment assignment, string title, User? assignee, WorkStatus status, int? dueInDays = null, string? notes = null) => new()
        {
            AssignmentId = assignment.Id, Title = title, AssigneeId = assignee?.Id, Status = status,
            DueAt = dueInDays is null ? null : DueIn(dueInDays.Value), Notes = notes,
            CreatedAt = now.AddDays(-10), UpdatedAt = now
        };

        db.Tasks.AddRange(
            T(aApi, "Entities, DbContext and seed data", cem, WorkStatus.Completed, -3),
            T(aApi, "Repositories + AutoMapper profile", cem, WorkStatus.Completed, -2),
            T(aApi, "Controllers: all six verbs", shakib, WorkStatus.InProgress, 2, "Courses, Groups, Assignments, Tasks"),
            T(aApi, "MVC client screens", emily, WorkStatus.InProgress, 3),
            T(aApi, "Dockerfile, push image to ECR", shakib, WorkStatus.ToDo, 4),
            T(aApi, "Apigee proxy + Verify API Key", emily, WorkStatus.ToDo, 5),
            T(aApi, "Developer portal page", null, WorkStatus.ToDo, 5),
            T(aReport, "Architecture diagram", cem, WorkStatus.ToDo, 7),
            T(aReport, "ER diagram + sample data", emily, WorkStatus.ToDo, 7),
            T(aReport, "Lessons learnt section", shakib, WorkStatus.ToDo, 8),
            T(aSprint, "Fix checkout bug", liam, WorkStatus.InProgress, 1),
            T(aSprint, "Prepare demo script", cem, WorkStatus.ToDo, 2),
            T(aSprint, "Collect feedback form", sofia, WorkStatus.Completed),
            T(aMuseumDb, "Draw ERD", sofia, WorkStatus.Completed),
            T(aRag, "Chunk and embed the PDF", arjun, WorkStatus.Completed),
            T(aRag, "Prompt template", emily, WorkStatus.InProgress, 2),
            T(aRag, "Evaluation questions", cem, WorkStatus.ToDo, 3),
            T(aGraphs, "Dijkstra implementation", noor, WorkStatus.Completed),
            T(aGraphs, "Bellman-Ford implementation", mateo, WorkStatus.InProgress, 1),
            T(aGraphs, "Complexity write-up", shakib, WorkStatus.ToDo, 1),
            T(aTests, "Risk register", hana, WorkStatus.ToDo, 3),
            T(aTests, "Entry/exit criteria", emily, WorkStatus.ToDo, 4),
            T(aMobile, "Room entities + DAO", arjun, WorkStatus.InProgress, 2),
            T(aMobile, "Timetable list screen", cem, WorkStatus.ToDo, 3),
            T(aShell, "Backup script", noor, WorkStatus.Completed),
            T(aShell, "logrotate config", hana, WorkStatus.InProgress, -1, "Late: waiting on VM access"),
            T(aOss, "Pick an issue", mateo, WorkStatus.ToDo, 5),
            T(aOss, "Set up dev environment", liam, WorkStatus.ToDo, 6),
            T(aDesign, "Class diagram", arjun, WorkStatus.ToDo, 4),
            T(aDesign, "Essay draft", noor, WorkStatus.ToDo, 6),
            T(aCloud, "Task definition JSON", hana, WorkStatus.Completed),
            T(aCloud, "CloudWatch log group", shakib, WorkStatus.InProgress, 4),
            T(aCloud, "Health check endpoint", emily, WorkStatus.ToDo, 5),
            T(aCloud2, "Pricing calculator estimate", hana, WorkStatus.ToDo, 10),
            T(aCloud2, "Teardown checklist", shakib, WorkStatus.ToDo, 12),
            T(aRag2, "Summarise papers", arjun, WorkStatus.Completed)
        );
        await db.SaveChangesAsync(ct);
    }
}
