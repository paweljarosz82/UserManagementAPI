using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Linq;

namespace UserManagementAPI.Middleware;

public class RequestResponseLoggingOptions
{
    public bool LogRequestBody { get; set; } = true;
    public bool LogResponseBody { get; set; } = true;
    public int MaxBodyLengthToLog { get; set; } = 4096; // 4 KB
    public string[] SensitiveHeaders { get; set; } = new[] { "Authorization", "Cookie", "Set-Cookie" };
}

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
    private readonly RequestResponseLoggingOptions _options;

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger, IOptions<RequestResponseLoggingOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task Invoke(HttpContext context)
    {
        var request = context.Request;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        string requestBodyText = string.Empty;
        if (_options.LogRequestBody && request.ContentLength is > 0)
        {
            request.EnableBuffering();
            request.Body.Position = 0;
            using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
            requestBodyText = await reader.ReadToEndAsync();
            request.Body.Position = 0;
            requestBodyText = Truncate(requestBodyText, _options.MaxBodyLengthToLog);
        }

        _logger.LogInformation("HTTP Request {Method} {Path}{Query} Headers={Headers} Body={Body}",
            request.Method,
            request.Path,
            request.QueryString,
            SerializeHeaders(request.Headers, _options.SensitiveHeaders),
            _options.LogRequestBody ? requestBodyText : "<disabled>");

        var originalBodyStream = context.Response.Body;
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            string responseBodyText = string.Empty;
            if (_options.LogResponseBody)
            {
                using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
                responseBodyText = await reader.ReadToEndAsync();
                responseBodyText = Truncate(responseBodyText, _options.MaxBodyLengthToLog);
            }

            context.Response.Body.Seek(0, SeekOrigin.Begin);
            await context.Response.Body.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;

            _logger.LogInformation("HTTP Response {StatusCode} for {Method} {Path}{Query} in {Elapsed} ms Body={Body}",
                context.Response.StatusCode,
                request.Method,
                request.Path,
                request.QueryString,
                sw.ElapsedMilliseconds,
                _options.LogResponseBody ? responseBodyText : "<disabled>");
        }
    }

    private static string Truncate(string value, int maxLen)
    {
        if (string.IsNullOrEmpty(value)) return value ?? string.Empty;
        if (value.Length <= maxLen) return value;
        return value.Substring(0, maxLen) + $"... (truncated to {maxLen} chars)";
    }

    private static string SerializeHeaders(IHeaderDictionary headers, string[] sensitive)
    {
        var sb = new StringBuilder();
        bool first = true;
        foreach (var kv in headers)
        {
            if (!first) sb.Append(", ");
            first = false;
            var key = kv.Key;
            var isSensitive = sensitive.Any(s => string.Equals(s, key, System.StringComparison.OrdinalIgnoreCase));
            var value = isSensitive ? "<redacted>" : string.Join(";", kv.Value.ToArray());
            sb.Append(key).Append('=').Append(value);
        }
        return sb.ToString();
    }
}

public static class RequestResponseLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}