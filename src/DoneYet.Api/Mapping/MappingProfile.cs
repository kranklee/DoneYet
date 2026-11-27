using AutoMapper;
using DoneYet.Api.Dtos.Assignments;
using DoneYet.Api.Dtos.Auth;
using DoneYet.Api.Dtos.Courses;
using DoneYet.Api.Dtos.Groups;
using DoneYet.Api.Dtos.Tasks;
using DoneYet.Api.Models;

namespace DoneYet.Api.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Users
        CreateMap<User, UserDto>();

        // Courses
        CreateMap<Course, CourseReadDto>()
            .ForMember(d => d.InstructorName, o => o.MapFrom(s => s.Instructor != null ? s.Instructor.FullName : null))
            .ForMember(d => d.GroupCount, o => o.MapFrom(s => s.Groups.Count));
        CreateMap<CourseCreateDto, Course>();
        CreateMap<CourseUpdateDto, Course>();
        CreateMap<Course, CoursePatchDto>();
        CreateMap<CoursePatchDto, Course>(); // explicit instead of ReverseMap: no accidental unflattening of *Id fields

        // Groups
        CreateMap<GroupMember, GroupMemberDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.User.FullName))
            .ForMember(d => d.Email, o => o.MapFrom(s => s.User.Email))
            .ForMember(d => d.Role, o => o.MapFrom(s => s.User.Role));
        CreateMap<Group, GroupReadDto>()
            .ForMember(d => d.CourseCode, o => o.MapFrom(s => s.Course.Code))
            .ForMember(d => d.CourseTitle, o => o.MapFrom(s => s.Course.Title))
            .ForMember(d => d.OwnerName, o => o.MapFrom(s => s.Owner.FullName))
            .ForMember(d => d.AssignmentCount, o => o.MapFrom(s => s.Assignments.Count))
            .ForMember(d => d.Members, o => o.MapFrom(s => s.Members.OrderBy(m => m.JoinedAt)));
        CreateMap<GroupCreateDto, Group>()
            .ForMember(d => d.Members, o => o.Ignore());
        CreateMap<GroupUpdateDto, Group>();
        CreateMap<Group, GroupPatchDto>();
        CreateMap<GroupPatchDto, Group>(); // explicit instead of ReverseMap: no accidental unflattening of *Id fields

        // Assignments
        CreateMap<Assignment, AssignmentReadDto>()
            .ForMember(d => d.GroupName, o => o.MapFrom(s => s.Group.Name))
            .ForMember(d => d.CourseId, o => o.MapFrom(s => s.Group.CourseId))
            .ForMember(d => d.CourseCode, o => o.MapFrom(s => s.Group.Course.Code))
            .ForMember(d => d.TaskCount, o => o.MapFrom(s => s.Tasks.Count))
            .ForMember(d => d.CompletedTaskCount, o => o.MapFrom(s => s.Tasks.Count(t => t.Status == WorkStatus.Completed)));
        CreateMap<AssignmentCreateDto, Assignment>();
        CreateMap<AssignmentUpdateDto, Assignment>();
        CreateMap<Assignment, AssignmentPatchDto>();
        CreateMap<AssignmentPatchDto, Assignment>(); // explicit instead of ReverseMap: no accidental unflattening of *Id fields

        // Tasks
        CreateMap<TaskItem, TaskReadDto>()
            .ForMember(d => d.AssignmentTitle, o => o.MapFrom(s => s.Assignment.Title))
            .ForMember(d => d.GroupId, o => o.MapFrom(s => s.Assignment.GroupId))
            .ForMember(d => d.AssigneeName, o => o.MapFrom(s => s.Assignee != null ? s.Assignee.FullName : null));
        CreateMap<TaskCreateDto, TaskItem>();
        CreateMap<TaskUpdateDto, TaskItem>();
        CreateMap<TaskItem, TaskPatchDto>();
        CreateMap<TaskPatchDto, TaskItem>(); // explicit instead of ReverseMap: no accidental unflattening of *Id fields
    }
}
