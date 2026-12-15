using static Experience2Notion.UnitTests.Services.NotionClientTests.NotionTestContext;

namespace Experience2Notion.UnitTests.Services.NotionClientTests;

public class CreateMusicAlbumPageAsyncTests
{
    private const string Link = "https://example.test/";

    [Fact]
    public async Task 発売日が年月日ならアーティストと発売日を音楽アルバムに登録する()
    {
        const string date = "2025-01-02";
        using var context = NotionTestContext.ForPage();

        var result = await context.Client.CreateMusicAlbumPageAsync("A", ["X"], Link, date, "first");

        Assert.Equal("page", result.Url);
        var page = context.Page;
        var props = page.GetProperty("properties");
        AssertProperties(props, "音楽アルバム", Link);
        Assert.Equal("X", props.GetProperty("著者/アーティスト").GetProperty("multi_select")[0].GetProperty("name").GetString());
        Assert.False(props.TryGetProperty("開始日", out _));
        Assert.False(props.TryGetProperty("完了日", out _));
        Assert.Equal(date, Start(props, "発売日"));
        AssertImages(page, "first");
    }

    [Theory]
    [InlineData("2025")]
    [InlineData("2025-01")]
    public async Task 日が不明なら発売日を省略して登録する(string date)
    {
        using var context = NotionTestContext.ForPage();

        await context.Client.CreateMusicAlbumPageAsync("A", ["X"], Link, date, "first");

        Assert.False(context.Page.GetProperty("properties").TryGetProperty("発売日", out _));
    }
}
