using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace TogoleseSolidarity.APP.Services;

public sealed class DedupHttpMessageHandler : DelegatingHandler
{
    private readonly ConcurrentDictionary<string, Task<CachedResponse>> _inFlightRequests = new();

    public DedupHttpMessageHandler()
    {
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Only deduplicate GET requests (safe/idempotent)
        if (request.Method != HttpMethod.Get || request.RequestUri is null)
        {
            return await base.SendAsync(CloneRequest(request), cancellationToken).ConfigureAwait(false);
        }

        var key = BuildKey(request);

        // Get or create the in-flight task that will fetch and cache the response bytes
        var fetchTask = _inFlightRequests.GetOrAdd(key, _ => FetchAndCacheResponseAsync(CloneRequest(request), cancellationToken));

        CachedResponse cachedResponse;
        try
        {
            cachedResponse = await fetchTask.ConfigureAwait(false);
        }
        finally
        {
            // Ensure we remove the entry once the fetch task completes (successful or faulted)
            _inFlightRequests.TryRemove(key, out _);
        }

        // Build a fresh HttpResponseMessage for this caller from the cached response
        return cachedResponse.ToHttpResponseMessage(request.RequestUri);
    }

    // Performs the actual network call and caches status, headers and content bytes.
    private async Task<CachedResponse> FetchAndCacheResponseAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        var bytes = response.Content is not null
            ? await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)
            : Array.Empty<byte>();

        var responseHeaders = response.Headers?.ToList() ?? new List<KeyValuePair<string, IEnumerable<string>>>();
        var contentHeaders = response.Content?.Headers?.ToList() ?? new List<KeyValuePair<string, IEnumerable<string>>>();

        return new CachedResponse(response.StatusCode, response.ReasonPhrase, response.Version, responseHeaders, contentHeaders, bytes);
    }

    // Build a dictionary key representing the request identity to dedupe on.
    // You may extend this to include headers that affect server response (like Accept, custom query flags, etc.)
    private static string BuildKey(HttpRequestMessage request)
    {
        // Use request URI (including query) as the primary key.
        // Also include Accept header media types because server may vary response format.
        var sb = new StringBuilder();
        sb.Append(request.RequestUri!.ToString().ToLowerInvariant());

        if (request.Headers.Accept?.Any() == true)
        {
            sb.Append("|accept:");
            foreach (var mt in request.Headers.Accept.OrderBy(a => a.MediaType))
            {
                sb.Append(mt.ToString()).Append(",");
            }
        }

        return sb.ToString();
    }

    // Helper to clone a request (without content bytes for GETs — GETs usually have no body).
    private static HttpRequestMessage CloneRequest(HttpRequestMessage original)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri)
        {
            Version = original.Version
        };

        // Copy headers
        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        // Copy properties if any (non-standard in many apps)
        foreach (var prop in original.Options)
            clone.Options.Set(new HttpRequestOptionsKey<object>(prop.Key), prop.Value);

        // If there's content (rare for GET), copy it as bytes
        if (original.Content is not null)
        {
            var bytes = original.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            clone.Content = new ByteArrayContent(bytes);
            foreach (var header in original.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return clone;
    }

    // Internal cached response container
    private sealed class CachedResponse
    {
        public HttpStatusCode StatusCode { get; }
        public string? ReasonPhrase { get; }
        public Version Version { get; }
        public IReadOnlyList<KeyValuePair<string, IEnumerable<string>>> Headers { get; }
        public IReadOnlyList<KeyValuePair<string, IEnumerable<string>>> ContentHeaders { get; }
        public byte[] ContentBytes { get; }

        public CachedResponse(
            HttpStatusCode statusCode,
            string? reasonPhrase,
            Version version,
            IReadOnlyList<KeyValuePair<string, IEnumerable<string>>> headers,
            IReadOnlyList<KeyValuePair<string, IEnumerable<string>>> contentHeaders,
            byte[] contentBytes)
        {
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
            Version = version;
            Headers = headers;
            ContentHeaders = contentHeaders;
            ContentBytes = contentBytes;
        }

        public HttpResponseMessage ToHttpResponseMessage(Uri requestUri)
        {
            var response = new HttpResponseMessage(StatusCode)
            {
                ReasonPhrase = ReasonPhrase,
                Version = Version,
                RequestMessage = new HttpRequestMessage(HttpMethod.Get, requestUri)
            };

            // copy response headers
            foreach (var h in Headers)
            {
                response.Headers.TryAddWithoutValidation(h.Key, h.Value);
            }

            // set content
            response.Content = new ByteArrayContent(ContentBytes);

            // copy content headers
            foreach (var ch in ContentHeaders)
            {
                response.Content.Headers.TryAddWithoutValidation(ch.Key, ch.Value);
            }

            return response;
        }
    }
}
