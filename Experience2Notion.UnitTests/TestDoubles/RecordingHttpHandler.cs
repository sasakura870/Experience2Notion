using System.Net;

namespace Experience2Notion.UnitTests.TestDoubles;

internal sealed class RecordingHttpHandler(params (HttpStatusCode Status, string Body)[] responses) : HttpMessageHandler
{
    public List<Uri> Calls { get; } = [];
    public string? Page { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var uri = request.RequestUri!;
        if (uri.AbsolutePath == "/v1/pages")
            Page = await request.Content!.ReadAsStringAsync(token);

        if (Calls.Count >= responses.Length)
            throw new InvalidOperationException("想定外のHTTP呼び出しです。");

        var response = responses[Calls.Count];
        Calls.Add(uri);
        return new HttpResponseMessage(response.Status) { Content = new StringContent(response.Body) };
    }
}
