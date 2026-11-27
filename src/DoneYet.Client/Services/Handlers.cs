using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace DoneYet.Client.Services;

public class BearerTokenHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    public const string TokenClaim = "access_token";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = accessor.HttpContext?.User.FindFirstValue(TokenClaim);
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, ct);
    }
}

public class WireLogHandler(WireLog log, IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var who = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email) ?? "signed-out";
        var watch = Stopwatch.StartNew();
        try
        {
            var response = await base.SendAsync(request, ct);
            log.Add(who, new WireEntry(DateTime.UtcNow, request.Method.Method, request.RequestUri?.PathAndQuery ?? "", (int)response.StatusCode, watch.ElapsedMilliseconds));
            return response;
        }
        catch
        {
            log.Add(who, new WireEntry(DateTime.UtcNow, request.Method.Method, request.RequestUri?.PathAndQuery ?? "", 0, watch.ElapsedMilliseconds));
            throw;
        }
    }
}

public record WireEntry(DateTime At, string Method, string Path, int Status, long Milliseconds);

public class WireLog
{
    private const int Capacity = 15;
    private readonly ConcurrentDictionary<string, LinkedList<WireEntry>> _byUser = new();

    public void Add(string user, WireEntry entry)
    {
        var list = _byUser.GetOrAdd(user, _ => new LinkedList<WireEntry>());
        lock (list)
        {
            list.AddFirst(entry);
            while (list.Count > Capacity) list.RemoveLast();
        }
    }

    public IReadOnlyList<WireEntry> For(string user)
    {
        if (!_byUser.TryGetValue(user, out var list)) return Array.Empty<WireEntry>();
        lock (list) return list.ToList();
    }
}
