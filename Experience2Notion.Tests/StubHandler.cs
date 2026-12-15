using System.Net;

namespace Experience2Notion.Tests;

internal sealed class StubHandler(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
{
    public List<Uri> Calls { get; } = [];
    public string? Page { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var uri = request.RequestUri!;
        if (uri.AbsolutePath == "/v1/pages")
            Page = await request.Content!.ReadAsStringAsync(token);

        var response = responses[Calls.Count];
        Calls.Add(uri);
        return new HttpResponseMessage(response.Status) { Content = new StringContent(response.Body) };
    }
}
