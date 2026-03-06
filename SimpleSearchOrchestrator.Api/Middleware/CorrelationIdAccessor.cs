namespace SimpleSearchOrchestrator.Api.Middleware;

public static class CorrelationIdAccessor
{
    private const string HeaderName = "X-Correlation-Id";

    public static string GetOrCreate(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var headerValue)
            && !string.IsNullOrWhiteSpace(headerValue)
            ? headerValue.ToString()
            : Guid.NewGuid().ToString("N");

        context.Response.Headers[HeaderName] = correlationId;
        context.Items[HeaderName] = correlationId;

        return correlationId;
    }
}
