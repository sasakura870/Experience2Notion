using Experience2Notion.Services;
using Experience2Notion.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text.Json;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.NotionClientTests;

internal sealed class NotionTestContext : IDisposable
{
    private const string Schema = """
        {"properties":{
          "著者/アーティスト":{"multi_select":{"options":[]}},
          "ステータス":{"status":{"options":[{"name":"未着手"}]}},
          "ジャンル":{"select":{"options":[{"name":"書籍"},{"name":"音楽アルバム"},{"name":"飲食店"}]}}
        }}
        """;

    private readonly RecordingHttpHandler _handler;
    private readonly HttpClient _http;
    public NotionClient Client { get; }
    public IReadOnlyList<Uri> Calls => _handler.Calls;

    public NotionTestContext(params (HttpStatusCode Status, string Body)[] responses)
    {
        _handler = new RecordingHttpHandler([(OK, Schema), .. responses]);
        _http = new HttpClient(_handler);
        Client = new NotionClient(NullLogger<NotionClient>.Instance, _http, "stub", Guid.Empty.ToString());
    }

    public static NotionTestContext ForPage() => new((OK, """{"url":"page"}"""));

    public JsonElement Page => JsonSerializer.Deserialize<JsonElement>(_handler.Page!);

    public static void AssertProperties(JsonElement props, string genre, string link)
    {
        Assert.Equal("A", props.GetProperty("タイトル").GetProperty("title")[0].GetProperty("text").GetProperty("content").GetString());
        Assert.Equal(link, props.GetProperty("リンク").GetProperty("url").GetString());
        Assert.Equal(genre, props.GetProperty("ジャンル").GetProperty("select").GetProperty("name").GetString());
        Assert.Equal("未着手", props.GetProperty("ステータス").GetProperty("status").GetProperty("name").GetString());
    }

    public static void AssertImages(JsonElement page, params string[] ids)
    {
        var children = page.GetProperty("children");
        Assert.Equal(ids.Length * 2, children.GetArrayLength());
        for (int i = 0; i < ids.Length; i++)
        {
            var paragraph = children[2 * i];
            var imageBlock = children[2 * i + 1];
            AssertBlockType(paragraph, "paragraph");
            AssertBlockType(imageBlock, "image");
            Assert.Empty(paragraph.GetProperty("paragraph").GetProperty("rich_text").EnumerateArray());
            var image = imageBlock.GetProperty("image");
            Assert.Equal("file_upload", image.GetProperty("type").GetString());
            Assert.Equal(ids[i], image.GetProperty("file_upload").GetProperty("id").GetString());
        }
    }

    private static void AssertBlockType(JsonElement block, string expected)
    {
        var type = Assert.Single(block.EnumerateObject(), property => property.NameEquals("type"));
        Assert.Equal(expected, type.Value.GetString());
    }

    public static string? Start(JsonElement props, string key)
        => props.GetProperty(key).GetProperty("date").GetProperty("start").GetString();

    public void Dispose() => _http.Dispose();
}
