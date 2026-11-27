using System.Text.Json.Serialization;

namespace DoneYet.Api.Models;

// The converter attribute sits on the enum itself so every serializer (MVC, PATCH values, tests)
// reads and writes "InProgress" instead of 1.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserRole
{
    Student,
    Instructor
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WorkStatus
{
    ToDo,
    InProgress,
    Completed
}
