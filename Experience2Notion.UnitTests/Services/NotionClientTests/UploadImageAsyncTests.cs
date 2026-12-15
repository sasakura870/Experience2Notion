using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.NotionClientTests;

public class UploadImageAsyncTests
{
    [Fact]
    public async Task アップロード枠の作成失敗時は画像を送信せず例外を送出する()
    {
        using var context = new NotionTestContext((BadRequest, "{}"));

        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => context.Client.UploadImageAsync("a.jpg", [], "image/jpeg"));

        Assert.Equal(BadRequest, error.StatusCode);
        Assert.Equal(2, context.Calls.Count);
        Assert.Equal("/v1/file_uploads", context.Calls[1].AbsolutePath);
    }

    [Fact]
    public async Task 画像の送信失敗時は仮のIDを返さず例外を送出する()
    {
        using var context = new NotionTestContext((OK, """{"id":"temp"}"""), (BadRequest, "{}"));

        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => context.Client.UploadImageAsync("a.jpg", [], "image/jpeg"));

        Assert.Equal(BadRequest, error.StatusCode);
        Assert.Equal(3, context.Calls.Count);
        Assert.Equal("/v1/file_uploads", context.Calls[1].AbsolutePath);
        Assert.Equal("/v1/file_uploads/temp/send", context.Calls[2].AbsolutePath);
    }
}
