using Experience2Notion.Services;
using Experience2Notion.UnitTests.TestDoubles;
using Google.Apis.Books.v1.Data;
using Microsoft.Extensions.Logging.Abstractions;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.BookCoverClientTests;

public class DownloadCoverAsyncTests
{
    private static Volume.VolumeInfoData Book() => new()
    {
        ImageLinks = new() { Large = "https://example.test/large", Small = "https://example.test/small" }
    };

    [Fact]
    public async Task 書影取得が404の場合はGoogleBooksの最大サイズの画像を取得する()
    {
        var handler = new RecordingHttpHandler((NotFound, ""), (OK, "data"));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var result = await client.DownloadCoverAsync("1-2 3", Book());

        Assert.Equal("data"u8.ToArray(), result.ImageData);
        Assert.Equal(["/b/isbn/123-L.jpg", "/large"], handler.Calls.Select(u => u.AbsolutePath));
    }

    [Fact]
    public async Task 書影取得が500の場合は代替取得せず例外を送出する()
    {
        var handler = new RecordingHttpHandler((InternalServerError, ""));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.DownloadCoverAsync("123", Book()));

        Assert.Equal(InternalServerError, error.StatusCode);
        Assert.Single(handler.Calls);
    }
}
