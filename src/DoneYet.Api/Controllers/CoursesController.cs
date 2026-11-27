using AutoMapper;
using DoneYet.Api.Dtos.Common;
using DoneYet.Api.Dtos.Courses;
using DoneYet.Api.Models;
using DoneYet.Api.Repositories;
using DoneYet.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoneYet.Api.Controllers;

[Route("api/v1/courses")]
public class CoursesController(
    ICourseRepository courses,
    IUserRepository users,
    IMapper mapper,
    ICurrentUser me) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<CourseReadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CourseReadDto>>> GetAll([FromQuery] string? term, CancellationToken ct) =>
        Ok(mapper.Map<List<CourseReadDto>>(await courses.GetAllAsync(term, ct)));

    [HttpGet("{id:int}", Name = nameof(GetCourseById))]
    [ProducesResponseType<CourseReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseReadDto>> GetCourseById(int id, CancellationToken ct)
    {
        var course = await courses.GetDetailsAsync(id, ct);
        return course is null ? NotFoundProblem("Course", id) : Ok(mapper.Map<CourseReadDto>(course));
    }

    [HttpPost]
    [ProducesResponseType<CourseReadDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseReadDto>> Create(CourseCreateDto dto, CancellationToken ct)
    {
        dto.Code = NormalizeCode(dto.Code);
        dto.Term = dto.Term.Trim();
        dto.Title = dto.Title.Trim();

        var problem = await ValidateAsync(dto.Code, dto.Term, dto.InstructorId, exceptId: null, ct);
        if (problem is not null) return problem;

        var course = mapper.Map<Course>(dto);
        course.CreatedById = me.Id;
        course.CreatedAt = DateTime.UtcNow;

        await courses.AddAsync(course, ct);
        await courses.SaveChangesAsync(ct);

        var created = await courses.GetDetailsAsync(course.Id, ct);
        return CreatedAtRoute(nameof(GetCourseById), new { id = course.Id }, mapper.Map<CourseReadDto>(created));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<CourseReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseReadDto>> Replace(int id, CourseUpdateDto dto, CancellationToken ct)
    {
        var course = await courses.FindAsync(id, ct);
        if (course is null) return NotFoundProblem("Course", id);
        if (course.CreatedById != me.Id) return ForbiddenProblem("Only the person who created this course can change it.");

        dto.Code = NormalizeCode(dto.Code);
        dto.Term = dto.Term.Trim();
        dto.Title = dto.Title.Trim();

        var problem = await ValidateAsync(dto.Code, dto.Term, dto.InstructorId, exceptId: id, ct);
        if (problem is not null) return problem;

        mapper.Map(dto, course);
        await courses.SaveChangesAsync(ct);

        return Ok(mapper.Map<CourseReadDto>(await courses.GetDetailsAsync(id, ct)));
    }

    [HttpPatch("{id:int}")]
    [Consumes("application/json-patch+json", "application/json")]
    [ProducesResponseType<CourseReadDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseReadDto>> Patch(int id, [FromBody] List<PatchOperationDto> patch, CancellationToken ct)
    {
        var course = await courses.FindAsync(id, ct);
        if (course is null) return NotFoundProblem("Course", id);
        if (course.CreatedById != me.Id) return ForbiddenProblem("Only the person who created this course can change it.");

        var dto = mapper.Map<CoursePatchDto>(course);
        if (!TryApplyPatch(dto, patch)) return ValidationProblem(ModelState);

        dto.Code = NormalizeCode(dto.Code);
        dto.Term = dto.Term.Trim();
        dto.Title = dto.Title.Trim();

        var problem = await ValidateAsync(dto.Code, dto.Term, dto.InstructorId, exceptId: id, ct);
        if (problem is not null) return problem;

        mapper.Map(dto, course);
        await courses.SaveChangesAsync(ct);

        return Ok(mapper.Map<CourseReadDto>(await courses.GetDetailsAsync(id, ct)));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var course = await courses.FindAsync(id, ct);
        if (course is null) return NotFoundProblem("Course", id);
        if (course.CreatedById != me.Id) return ForbiddenProblem("Only the person who created this course can delete it.");
        if (await courses.HasGroupsAsync(id, ct))
            return ConflictProblem("This course still has groups. Delete or move those groups first.");

        courses.Remove(course);
        await courses.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private async Task<ActionResult?> ValidateAsync(string code, string term, int? instructorId, int? exceptId, CancellationToken ct)
    {
        if (await courses.CodeTakenAsync(code, term, exceptId, ct))
            return ConflictProblem($"{code} already exists for {term}.");

        if (instructorId is not null)
        {
            var instructor = await users.GetByIdAsync(instructorId.Value, ct);
            if (instructor is null || instructor.Role != UserRole.Instructor)
                return FieldProblem("instructorId", "InstructorId must be the id of a user with the Instructor role.");
        }

        return null;
    }
}
