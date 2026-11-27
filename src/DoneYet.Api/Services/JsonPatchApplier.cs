using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoneYet.Api.Dtos.Common;

namespace DoneYet.Api.Services;

public static class JsonPatchApplier
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static IReadOnlyList<string> Apply<T>(T target, IReadOnlyList<PatchOperationDto>? operations) where T : class
    {
        var errors = new List<string>();
        if (operations is null || operations.Count == 0)
        {
            errors.Add("The patch document is empty. Send an array such as [{\"op\":\"replace\",\"path\":\"/status\",\"value\":\"Completed\"}].");
            return errors;
        }

        var properties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite)
            .ToList();

        for (var i = 0; i < operations.Count; i++)
        {
            var operation = operations[i];
            var name = (operation.Path ?? string.Empty).Trim().TrimStart('/');

            if (name.Length == 0 || name.Contains('/'))
            {
                errors.Add($"Operation {i}: path '{operation.Path}' must point to a top-level field, e.g. '/title'.");
                continue;
            }

            name = name.Replace("~1", "/").Replace("~0", "~");
            var property = properties.FirstOrDefault(p =>
                string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name, name, StringComparison.OrdinalIgnoreCase));

            if (property is null)
            {
                var allowed = string.Join(", ", properties.Select(p => "/" + JsonNamingPolicy.CamelCase.ConvertName(p.Name)));
                errors.Add($"Operation {i}: '{name}' cannot be patched. Allowed paths: {allowed}.");
                continue;
            }

            switch ((operation.Op ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "replace":
                case "add":
                    if (TryConvert(operation.Value, property.PropertyType, out var value, out var error))
                        property.SetValue(target, value);
                    else
                        errors.Add($"Operation {i} ({property.Name}): {error}");
                    break;

                case "remove":
                    if (AcceptsNull(property.PropertyType))
                        property.SetValue(target, null);
                    else
                        errors.Add($"Operation {i}: '{property.Name}' is required and cannot be removed. Use replace instead.");
                    break;

                case "test":
                    var current = JsonSerializer.Serialize(property.GetValue(target), property.PropertyType, SerializerOptions);
                    var expected = operation.Value?.GetRawText() ?? "null";
                    if (!JsonEquals(current, expected))
                        errors.Add($"Operation {i}: test failed, '{property.Name}' is {current}, not {expected}.");
                    break;

                default:
                    errors.Add($"Operation {i}: op '{operation.Op}' is not supported. Use replace, add, remove or test.");
                    break;
            }
        }

        return errors;
    }

    private static bool AcceptsNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;

    private static bool TryConvert(JsonElement? value, Type type, out object? result, out string error)
    {
        result = null;
        error = string.Empty;

        if (value is null || value.Value.ValueKind == JsonValueKind.Null)
        {
            if (AcceptsNull(type)) return true;
            error = "a value is required.";
            return false;
        }

        try
        {
            result = value.Value.Deserialize(type, SerializerOptions);
            if (result is null && !AcceptsNull(type))
            {
                error = "a value is required.";
                return false;
            }
            return true;
        }
        catch (JsonException)
        {
            var expected = Nullable.GetUnderlyingType(type) ?? type;
            error = expected.IsEnum
                ? $"'{value.Value.GetRawText()}' is not valid. Use one of: {string.Join(", ", Enum.GetNames(expected))}."
                : $"'{value.Value.GetRawText()}' is not a valid {expected.Name}.";
            return false;
        }
    }

    private static bool JsonEquals(string a, string b)
    {
        using var left = JsonDocument.Parse(a);
        using var right = JsonDocument.Parse(b);
        return JsonElement.DeepEquals(left.RootElement, right.RootElement);
    }
}
