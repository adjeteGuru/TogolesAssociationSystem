using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;

namespace TogoleseSolidarity.Functions;

public class ProxyApiFunction
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProxyApiFunction> _logger;
    private readonly Uri _apiBaseUri;

    private static readonly string[] s_methodsWithBody = new[] { "POST", "PUT", "PATCH" };

    public ProxyApiFunction(
     IHttpClientFactory httpClientFactory,
     ILogger<ProxyApiFunction> logger,
     IOptions<ProxyOptions> options)
    {
        _httpClient = httpClientFactory.CreateClient("ProxyApi");
        _logger = logger;

        string apiBaseUrl = options.Value.ApiBaseUrl;

        if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out Uri? apiBaseUri))
        {
            throw new InvalidOperationException(
                $"Invalid ApiBaseUrl configuration: '{apiBaseUrl}'.");
        }

        _apiBaseUri = apiBaseUri;
    }

    [Function("ProxyApi")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(
            AuthorizationLevel.Anonymous,
            "get",
            "post",
            "put",
            "patch",
            "delete",
            "options",
            Route = "api/{controller}/{*path}")]
        HttpRequestData req,
        string controller,
        string? path)
    {
        // Handle CORS pre-flight
        if (string.Equals(req.Method, "OPTIONS", StringComparison.OrdinalIgnoreCase))
        {
            HttpResponseData preflight =
                req.CreateResponse(HttpStatusCode.NoContent);

            AddCorsHeaders(preflight);

            return preflight;
        }

        string trimmedPath =
            string.IsNullOrWhiteSpace(path)
                ? string.Empty
                : "/" + path.TrimStart('/');

        Uri targetUri = new(
            $"{_apiBaseUri.AbsoluteUri.TrimEnd('/')}/api/v1/{controller}{trimmedPath}{req.Url.Query}");

        try
        {
            using HttpRequestMessage requestMessage =
                new(new HttpMethod(req.Method), targetUri);

            CopyRequestHeaders(req, requestMessage);

            if (req.Body != null &&
                s_methodsWithBody.Contains(req.Method, StringComparer.OrdinalIgnoreCase))
            {
                requestMessage.Content = new StreamContent(req.Body);

                if (req.Headers.TryGetValues(
                    "Content-Type",
                    out IEnumerable<string>? contentTypes))
                {
                    string? contentType = contentTypes.FirstOrDefault();

                    if (!string.IsNullOrWhiteSpace(contentType))
                    {
                        if (MediaTypeHeaderValue.TryParse(
                            contentType,
                            out MediaTypeHeaderValue? mediaType))
                        {
                            requestMessage.Content.Headers.ContentType = mediaType;
                        }
                    }
                }
            }

            _logger.LogInformation(
                "Proxying {Method} request to {TargetUri}",
                req.Method,
                targetUri);

            using HttpResponseMessage backendResponse = await _httpClient.SendAsync(
                    requestMessage,
                    HttpCompletionOption.ResponseHeadersRead);

            _logger.LogInformation(
                "Backend returned {StatusCode} for {TargetUri}",
                (int)backendResponse.StatusCode,
                targetUri);

            HttpResponseData response = req.CreateResponse(backendResponse.StatusCode);

            CopyResponseHeaders(backendResponse, response);

            if (backendResponse.Content != null)
            {
                await backendResponse.Content.CopyToAsync(response.Body);
            }

            AddCorsHeaders(response);

            return response;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(
                ex,
                "Backend API unavailable: {TargetUri}",
                targetUri);

            HttpResponseData response =
                req.CreateResponse(HttpStatusCode.BadGateway);

            AddCorsHeaders(response);

            await response.WriteStringAsync(
                "Backend API is unavailable.");

            return response;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(
                ex,
                "Backend API timeout: {TargetUri}",
                targetUri);

            HttpResponseData response =
                req.CreateResponse(HttpStatusCode.GatewayTimeout);

            AddCorsHeaders(response);

            await response.WriteStringAsync(
                "Backend API timed out.");

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while proxying request to {TargetUri}",
                targetUri);
            HttpResponseData response =
                req.CreateResponse(HttpStatusCode.InternalServerError);
            AddCorsHeaders(response);
            await response.WriteStringAsync(
                "An unexpected error occurred while processing the request.");
            return response;
        }
    }

    private static void CopyRequestHeaders(HttpRequestData req, HttpRequestMessage requestMessage)
    {
        // Forward headers except Host and handle Authorization explicitly.
        foreach (KeyValuePair<string, IEnumerable<string>> header in req.Headers)
        {
            if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase)) continue;
            if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase)) continue;
            requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (req.Headers.TryGetValues("Authorization", out IEnumerable<string>? authValues))
        {
            string? auth = authValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(auth))
            {
                if (AuthenticationHeaderValue.TryParse(auth, out AuthenticationHeaderValue? headerVal))
                {
                    requestMessage.Headers.Authorization = headerVal;
                }
                else
                {
                    requestMessage.Headers.TryAddWithoutValidation("Authorization", auth);
                }
            }
        }
    }

    private static void CopyResponseHeaders(HttpResponseMessage backendResponse, HttpResponseData response)
    {
        foreach (KeyValuePair<string, IEnumerable<string>> header in backendResponse.Headers)
        {
            TryAddHeader(response, header.Key, header.Value);
        }

        if (backendResponse.Content != null)
        {
            foreach (KeyValuePair<string, IEnumerable<string>> header in backendResponse.Content.Headers)
            {
                if (header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                    continue;

                TryAddHeader(response, header.Key, header.Value);
            }
        }
    }

    private static void TryAddHeader(HttpResponseData response, string key, IEnumerable<string> values)
    {
        try
        {
            response.Headers.Add(key, values.ToArray());
        }
        catch
        {
            // Ignore invalid or duplicate headers.
        }
    }

    private static void AddCorsHeaders(HttpResponseData response)
    {
        if (!response.Headers.Contains("Access-Control-Allow-Origin"))
            response.Headers.Add("Access-Control-Allow-Origin", "*");

        if (!response.Headers.Contains("Access-Control-Allow-Methods"))
            response.Headers.Add("Access-Control-Allow-Methods", "GET,POST,PUT,PATCH,DELETE,OPTIONS");

        if (!response.Headers.Contains("Access-Control-Allow-Headers"))
            response.Headers.Add("Access-Control-Allow-Headers", "Authorization,Content-Type");

        if (!response.Headers.Contains("Access-Control-Max-Age"))
            response.Headers.Add("Access-Control-Max-Age", "3600");
    }
}
