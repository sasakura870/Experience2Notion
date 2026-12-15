using Experience2Notion.Exceptions;
using Experience2Notion.Services;
using Google.Apis.Books.v1;
using Google.Apis.Books.v1.Data;
using Google.Apis.Http;
using Microsoft.Extensions.Logging.Abstractions;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.Tests;

public class GoogleBookSeacherTests
{
    private sealed class Factory(HttpMessageHandler handler) : Google.Apis.Http.IHttpClientFactory
    {
        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args)
            => new(new ConfigurableMessageHandler(handler));
    }

    [Fact]
    public async Task SearchByIsbnAsync_NoItems_ThrowsDomainException()
    {
        var stub = new StubHandler((OK, """{"totalItems":0}"""));
        using var service = new BooksService(new() { HttpClientFactory = new Factory(stub) });
        var search = new GoogleBookSeacher(NullLogger<GoogleBookSeacher>.Instance, service);

        await Assert.ThrowsAsync<Experience2NotionException>(() => search.SearchByIsbnAsync("123"));
        Assert.Contains("isbn:123", Uri.UnescapeDataString(Assert.Single(stub.Calls).Query));
    }
}

public class BookCoverClientTests
{
    private static Volume.VolumeInfoData Book() => new()
    {
        ImageLinks = new() { Large = "https://example.test/large", Small = "https://example.test/small" }
    };

    [Fact]
    public async Task DownloadCoverAsync_NotFound_UsesLargestFallback()
    {
        var stub = new StubHandler((NotFound, ""), (OK, "data"));
        using var http = new HttpClient(stub);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var result = await client.DownloadCoverAsync("1-2 3", Book());

        Assert.Equal("data"u8.ToArray(), result.ImageData);
        Assert.Equal(["/b/isbn/123-L.jpg", "/large"], stub.Calls.Select(u => u.AbsolutePath));
    }

    [Fact]
    public async Task DownloadCoverAsync_ServerError_SkipsFallback()
    {
        var stub = new StubHandler((InternalServerError, ""));
        using var http = new HttpClient(stub);
        var client = new BookCoverClient(NullLogger<BookCoverClient>.Instance, http);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.DownloadCoverAsync("123", Book()));

        Assert.Equal(InternalServerError, error.StatusCode);
        Assert.Single(stub.Calls);
    }
}

public class BraveSearchClientTests
{
    [Theory]
    [InlineData(OK)]
    [InlineData(TooManyRequests)]
    public async Task SearchAsync_EmptyOrRateLimited_DistinguishesRetryCondition(System.Net.HttpStatusCode status)
    {
        using var http = new HttpClient(new StubHandler((status, """{"web":{"results":[]}}""")));
        var client = new BraveSearchClient(NullLogger<BraveSearchClient>.Instance, http, "stub");

        var error = await Assert.ThrowsAsync<Experience2NotionException>(() => client.SearchAsync("test"));

        Assert.Equal(status == OK, error.Message.Contains("検索結果が見つかりませんでした"));
        if (status == TooManyRequests)
            Assert.Contains("429", error.Message);
    }
}

public class MusicAlbumSearchClientTests
{
    [Fact]
    public async Task SearchAlbumAsync_SameTitle_PicksEarliestDatedArtistMatchWithoutCover()
    {
        const string releases = """
            {"releases":[
              {"id":"other","title":"A","date":"1990","artist-credit":[{"name":"Y"}]},
              {"id":"missing","title":"A","artist-credit":[{"name":"X"}]},
              {"id":"later","title":"A","date":"2010","artist-credit":[{"name":"X"}]},
              {"id":"first","title":"A","date":"2001","artist-credit":[{"name":"X"}]}
            ]}
            """;
        var stub = new StubHandler((OK, releases), (NotFound, ""));
        using var http = new HttpClient(stub);
        var client = new MusicAlbumSearchClient(NullLogger<MusicAlbumSearchClient>.Instance, http);

        var album = await client.SearchAlbumAsync("A", " x ");

        Assert.NotNull(album);
        Assert.Equal("first", album.Id);
        Assert.Equal("/release/first", stub.Calls[1].AbsolutePath);
        Assert.Empty(album.Images);
    }
}
