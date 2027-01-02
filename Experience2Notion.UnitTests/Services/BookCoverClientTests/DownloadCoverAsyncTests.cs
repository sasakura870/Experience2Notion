using Experience2Notion.Exceptions;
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
    public async Task OpenLibraryで書影を取得できた場合はGoogleBooksにアクセスせず取得した画像を返す()
    {
        var handler = new RecordingHttpHandler((OK, "cover"), (OK, "fallback"));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var result = await client.DownloadCoverAsync("1-2 3", Book());

        var request = Assert.Single(handler.Calls);
        Assert.Equal("https://covers.openlibrary.org/b/isbn/123-L.jpg?default=false", request.AbsoluteUri);
        Assert.Equal("cover"u8.ToArray(), result.ImageData);
        Assert.Equal("text/plain", result.Mime);
    }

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

    [Fact]
    public async Task OpenLibraryが404で代替画像URLがない場合は追加通信せず書影なしの例外を送出する()
    {
        var handler = new RecordingHttpHandler((NotFound, ""), (OK, "unexpected"));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var error = await Assert.ThrowsAsync<Experience2NotionException>(
            () => client.DownloadCoverAsync("123", new Volume.VolumeInfoData()));

        Assert.Equal("書籍の表紙画像が見つかりませんでした。", error.Message);
        Assert.Equal(["https://covers.openlibrary.org/b/isbn/123-L.jpg?default=false"],
            handler.Calls.Select(uri => uri.AbsoluteUri));
    }

    [Fact]
    public async Task OpenLibraryが404で代替先も404の場合は書影なしの例外を送出する()
    {
        var handler = new RecordingHttpHandler((NotFound, ""), (NotFound, ""), (OK, "unexpected"));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var error = await Assert.ThrowsAsync<Experience2NotionException>(
            () => client.DownloadCoverAsync("123", Book()));

        Assert.Equal("書籍の表紙画像が見つかりませんでした。", error.Message);
        Assert.Equal(["https://covers.openlibrary.org/b/isbn/123-L.jpg?default=false", "https://example.test/large"],
            handler.Calls.Select(uri => uri.AbsoluteUri));
    }

    [Fact]
    public async Task OpenLibraryが404で代替先が500の場合は再試行せずHTTP500の例外を伝播する()
    {
        var handler = new RecordingHttpHandler((NotFound, ""), (InternalServerError, ""), (OK, "unexpected"));
        using var http = new HttpClient(handler);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.DownloadCoverAsync("123", Book()));

        Assert.Equal(InternalServerError, error.StatusCode);
        Assert.Equal(["https://covers.openlibrary.org/b/isbn/123-L.jpg?default=false", "https://example.test/large"],
            handler.Calls.Select(uri => uri.AbsoluteUri));
    }
}
