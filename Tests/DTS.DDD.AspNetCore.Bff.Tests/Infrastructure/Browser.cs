using System.Net;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;

/// <summary>
/// A browser with a cookie jar of its own. HttpClient keeps a <c>Secure</c> cookie off a plain http request, so the
/// jar sends the cookies itself. It keeps every response, so a test can look for a token in any of them.
/// </summary>
internal sealed class Browser(BffApplication application) : IDisposable
{
    private readonly HttpClient _client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { BaseAddress = application.Address };

    public Dictionary<string, string> Cookies { get; } = new(StringComparer.Ordinal);

    /// <summary>Every Set-Cookie header the browser received.</summary>
    public List<SetCookieHeaderValue> SetCookies { get; } = [];

    /// <summary>The status line, the headers and the body of every response.</summary>
    public StringBuilder Transcript { get; } = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Signs in as <paramref name="userId"/> with the code flow and returns the redirect after the callback.</summary>
    public async Task<Uri> SignInAsync(string userId, string returnPath = "/home")
    {
        var state = await StartSignInAsync(returnPath);
        var callback = await SendAsync(HttpMethod.Get, $"/bff/callback?code={application.Provider.CodeFor(state, userId)}&state={Uri.EscapeDataString(state)}");
        callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
        return callback.Headers.Location!;
    }

    /// <summary>Calls <c>/bff/sign-in</c> and returns the state that the BFF sent to the provider.</summary>
    public async Task<string> StartSignInAsync(string returnPath = "/home")
    {
        var start = await SendAsync(HttpMethod.Get, $"/bff/sign-in?return={Uri.EscapeDataString(returnPath)}&connection=azure&login_hint=ada%40example.test");
        start.StatusCode.Should().Be(HttpStatusCode.Redirect);
        return QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
    }

    /// <summary>Sends a request with the cookies of the jar, and stores the cookies of the response.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, bool csrf = false, string? origin = null, string? bearer = null, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (Cookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", Cookies.Select(cookie => $"{cookie.Key}={cookie.Value}")));
        }

        if (csrf)
        {
            request.Headers.Add("X-CSRF", "1");
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        if (bearer is not null)
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
        }

        var response = await _client.SendAsync(request, Cancellation);
        var body = await response.Content.ReadAsStringAsync(Cancellation);
        lock (Transcript)
        {
            Transcript.AppendLine($"{(int)response.StatusCode} {method} {path}").AppendLine(response.Headers.ToString()).AppendLine(body);
            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var cookie in SetCookieHeaderValue.ParseList([.. values]))
                {
                    SetCookies.Add(cookie);
                    var name = cookie.Name.ToString();
                    if (cookie.Expires < DateTimeOffset.UtcNow || cookie.MaxAge <= TimeSpan.Zero || cookie.Value.Length == 0)
                    {
                        Cookies.Remove(name);
                    }
                    else
                    {
                        Cookies[name] = cookie.Value.ToString();
                    }
                }
            }
        }

        return response;
    }

    /// <summary>Opens a websocket to <c>/ws</c> with the cookies of the jar. Returns the status of the handshake and the first message.</summary>
    public async Task<(HttpStatusCode Status, string? Message)> OpenWebSocketAsync(string? origin)
    {
        using var socket = new ClientWebSocket();
        socket.Options.CollectHttpResponseDetails = true;
        if (Cookies.Count > 0)
        {
            socket.Options.SetRequestHeader("Cookie", string.Join("; ", Cookies.Select(cookie => $"{cookie.Key}={cookie.Value}")));
        }

        if (origin is not null)
        {
            socket.Options.SetRequestHeader("Origin", origin);
        }

        var address = new UriBuilder(application.Address) { Scheme = "ws", Path = "/ws" }.Uri;
        try
        {
            await socket.ConnectAsync(address, Cancellation);
        }
        catch (WebSocketException)
        {
            return (socket.HttpStatusCode, null);
        }

        var buffer = new byte[256];
        var received = await socket.ReceiveAsync(buffer, Cancellation);
        return (socket.HttpStatusCode, Encoding.UTF8.GetString(buffer, 0, received.Count));
    }

    public void Dispose() => _client.Dispose();
}
