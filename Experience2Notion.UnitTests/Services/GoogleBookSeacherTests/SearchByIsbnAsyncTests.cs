using Experience2Notion.Exceptions;
using Experience2Notion.Services;
using Experience2Notion.UnitTests.TestDoubles;
using Google.Apis.Books.v1;
using Google.Apis.Books.v1.Data;
using Google.Apis.Http;
using Microsoft.Extensions.Logging.Abstractions;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.GoogleBookSeacherTests;

public class SearchByIsbnAsyncTests
{
    private sealed class Factory(HttpMessageHandler handler) : Google.Apis.Http.IHttpClientFactory
    {
        public ConfigurableHttpClient CreateHttpClient(CreateHttpClientArgs args)
            => new(new ConfigurableMessageHandler(handler));
    }

    [Fact]
    public async Task ISBNの検索結果が0件の場合は書籍が見つからない例外を送出する()
    {
        var handler = new RecordingHttpHandler((OK, """{"totalItems":0}"""));
        using var service = new BooksService(new() { HttpClientFactory = new Factory(handler) });
        var search = new GoogleBookSeacher(NullLogger<GoogleBookSeacher>.Instance, service);

        Task Search() => search.SearchByIsbnAsync("123");

        await Assert.ThrowsAsync<Experience2NotionException>(Search);
        Assert.Contains("isbn:123", Uri.UnescapeDataString(Assert.Single(handler.Calls).Query));
    }
}
