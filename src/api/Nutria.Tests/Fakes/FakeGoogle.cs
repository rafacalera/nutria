using System.Net.Http.Json;

namespace Nutria.Tests.Fakes;

/// <summary>Answers the token and user info requests that the login makes to Google.</summary>
public class FakeGoogle : HttpMessageHandler
{
    private readonly string _subject = Guid.NewGuid().ToString();

    public string Email { get; set; } = string.Empty;
    public bool IsVerified { get; set; } = true;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage
    {
        Content = request.Method == HttpMethod.Post
            ? JsonContent.Create(new { access_token = "token", token_type = "Bearer" })
            : JsonContent.Create(new { sub = _subject, name = "Ana", email = Email, email_verified = IsVerified })
    });
}
