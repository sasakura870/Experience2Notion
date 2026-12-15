using Experience2Notion.Services;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.Tests;

public class NotionClientTests
{
    private const string Schema = """
        {"properties":{
          "著者/アーティスト":{"multi_select":{"options":[]}},
          "ステータス":{"status":{"options":[{"name":"未着手"}]}},
          "ジャンル":{"select":{"options":[{"name":"書籍"},{"name":"音楽アルバム"},{"name":"飲食店"}]}}
        }}
        """;

    private static NotionClient Create(HttpClient http)
        => new(NullLogger<NotionClient>.Instance, http, "stub", Guid.Empty.ToString());

    [Theory]
    [InlineData("書籍", "2025-01-02")]
    [InlineData("書籍", "2025")]
    [InlineData("音楽アルバム", "2025-01-02")]
    [InlineData("音楽アルバム", "2025-01")]
    [InlineData("飲食店", "2025-01-02")]
    public async Task CreatePageAsync_ByGenre_PreservesPropertiesAndBlockOrder(string genre, string date)
    {
        const string link = "https://example.test/";
        var stub = new StubHandler((OK, Schema), (OK, """{"url":"page"}"""));
        using var http = new HttpClient(stub);
        var client = Create(http);

        var result = await (genre switch
        {
            "書籍" => client.CreateBookPageAsync("A", ["X"], link, date, "first"),
            "音楽アルバム" => client.CreateMusicAlbumPageAsync("A", ["X"], link, date, "first"),
            _ => client.CreateRestaurantPageAsync("A", "test", link, date, ["first", "second"])
        });

        Assert.Equal("page", result.Url);
        using var page = JsonDocument.Parse(stub.Page!);
        var props = page.RootElement.GetProperty("properties");
        Assert.Equal("A", props.GetProperty("タイトル").GetProperty("title")[0].GetProperty("text").GetProperty("content").GetString());
        Assert.Equal(link, props.GetProperty("リンク").GetProperty("url").GetString());
        Assert.Equal(genre, props.GetProperty("ジャンル").GetProperty("select").GetProperty("name").GetString());
        Assert.Equal("未着手", props.GetProperty("ステータス").GetProperty("status").GetProperty("name").GetString());

        if (genre == "飲食店")
        {
            Assert.Equal("test", props.GetProperty("場所").GetProperty("rich_text")[0].GetProperty("text").GetProperty("content").GetString());
            Assert.Equal(date, Start(props, "開始日"));
            Assert.Equal(date, Start(props, "完了日"));
            Assert.False(props.TryGetProperty("発売日", out _));
        }
        else
        {
            Assert.Equal("X", props.GetProperty("著者/アーティスト").GetProperty("multi_select")[0].GetProperty("name").GetString());
            Assert.False(props.TryGetProperty("開始日", out _));
            Assert.False(props.TryGetProperty("完了日", out _));
            if (date.Length == 10)
                Assert.Equal(date, Start(props, "発売日"));
            else
                Assert.False(props.TryGetProperty("発売日", out _));
        }

        var children = page.RootElement.GetProperty("children");
        string[] ids = genre == "飲食店" ? ["first", "second"] : ["first"];
        Assert.Equal(ids.Length * 2, children.GetArrayLength());
        for (int i = 0; i < ids.Length; i++)
        {
            Assert.Empty(children[2 * i].GetProperty("paragraph").GetProperty("rich_text").EnumerateArray());
            var image = children[2 * i + 1].GetProperty("image");
            Assert.Equal("file_upload", image.GetProperty("type").GetString());
            Assert.Equal(ids[i], image.GetProperty("file_upload").GetProperty("id").GetString());
        }
    }

    private static string? Start(JsonElement props, string key)
        => props.GetProperty(key).GetProperty("date").GetProperty("start").GetString();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UploadImageAsync_CreateOrSendFails_ThrowsWithoutReturningId(bool failCreate)
    {
        var stub = new StubHandler((OK, Schema), (failCreate ? BadRequest : OK, """{"id":"temp"}"""),
            (BadRequest, "{}"));
        using var http = new HttpClient(stub);
        var client = Create(http);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.UploadImageAsync("a.jpg", [], "image/jpeg"));

        Assert.Equal(BadRequest, error.StatusCode);
        Assert.Equal(failCreate ? 2 : 3, stub.Calls.Count);
        Assert.Equal("/v1/file_uploads", stub.Calls[1].AbsolutePath);
        if (!failCreate)
            Assert.Equal("/v1/file_uploads/temp/send", stub.Calls[2].AbsolutePath);
    }
}
