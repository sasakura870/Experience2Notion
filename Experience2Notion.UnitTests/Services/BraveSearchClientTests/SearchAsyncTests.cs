using Experience2Notion.Exceptions;
using Experience2Notion.Services;
using Experience2Notion.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.BraveSearchClientTests;

public class SearchAsyncTests
{
    [Fact]
    public async Task 検索結果が0件の場合は再検索の判定に使う文言を伝える()
    {
        using var http = new HttpClient(new RecordingHttpHandler((OK, """{"web":{"results":[]}}""")));
        var client = new BraveSearchClient(NullLogger<BraveSearchClient>.Instance, http, "stub");

        var error = await Assert.ThrowsAsync<Experience2NotionException>(() => client.SearchAsync("test"));

        Assert.Contains("検索結果が見つかりませんでした", error.Message);
    }

    [Fact]
    public async Task 検索が429の場合は0件の文言を含めずステータスコードを伝える()
    {
        using var http = new HttpClient(new RecordingHttpHandler((TooManyRequests, """{"web":{"results":[]}}""")));
        var client = new BraveSearchClient(NullLogger<BraveSearchClient>.Instance, http, "stub");

        var error = await Assert.ThrowsAsync<Experience2NotionException>(() => client.SearchAsync("test"));

        Assert.DoesNotContain("検索結果が見つかりませんでした", error.Message);
        Assert.Contains("429", error.Message);
    }
}
