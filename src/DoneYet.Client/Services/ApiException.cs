using System.Net;
using System.Text.Json;

namespace DoneYet.Client.Services;

public class ApiException(HttpStatusCode status, string title, string? detail,
    IReadOnlyDictionary<string, string[]>? errors = null) : Exception(detail ?? title)
{
    public HttpStatusCode Status { get; } = status;
    public string Title { get; } = title;
    public string? Detail { get; } = detail;
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();

    public const string GatewayTitle = "Rejected by the API gateway";

    public bool IsGatewayFault => Title == GatewayTitle;

    public string Summary =>
        !string.IsNullOrWhiteSpace(Detail) ? Detail! :
        Errors.Values.SelectMany(v => v).FirstOrDefault() ?? Title;

    public static async Task<ApiException> FromResponseAsync(HttpResponseMessage response)
    {
        var status = response.StatusCode;
        var fallbackTitle = $"{(int)status} {response.ReasonPhrase}";
        string body;
        try { body = await response.Content.ReadAsStringAsync(); } catch { body = string.Empty; }

        // Apigee answers a bad or missing key with its own JSON ({"fault":{"faultstring":...}}), not problem+json.
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("fault", out var fault) && fault.TryGetProperty("faultstring", out var faultString))
                return new ApiException(status, GatewayTitle, faultString.GetString());

            var title = root.TryGetProperty("title", out var t) ? t.GetString() ?? fallbackTitle : fallbackTitle;
            var detail = root.TryGetProperty("detail", out var d) ? d.GetString() : null;
            var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in e.EnumerateObject())
                    errors[field.Name] = field.Value.EnumerateArray().Select(x => x.GetString() ?? string.Empty).ToArray();
            }
            return new ApiException(status, title, detail, errors);
        }
        catch (JsonException)
        {
            return new ApiException(status, fallbackTitle, string.IsNullOrWhiteSpace(body) ? null : body.Length > 300 ? body[..300] : body);
        }
    }
}
