using static Experience2Notion.UnitTests.Services.NotionClientTests.NotionTestContext;

namespace Experience2Notion.UnitTests.Services.NotionClientTests;

public class CreateRestaurantPageAsyncTests
{
    private const string Link = "https://example.test/";

    [Fact]
    public async Task 飲食店の場所と訪問日を登録し開始日と完了日に同じ日付を設定する()
    {
        const string date = "2025-01-02";
        using var context = NotionTestContext.ForPage();

        var result = await context.Client.CreateRestaurantPageAsync("A", "test", Link, date, []);

        Assert.Equal("page", result.Url);
        var page = context.Page;
        var props = page.GetProperty("properties");
        AssertProperties(props, "飲食店", Link);
        Assert.Equal("test", props.GetProperty("場所").GetProperty("rich_text")[0].GetProperty("text").GetProperty("content").GetString());
        Assert.Equal(date, Start(props, "開始日"));
        Assert.Equal(date, Start(props, "完了日"));
        Assert.False(props.TryGetProperty("発売日", out _));
    }

    [Fact]
    public async Task 複数の画像IDを渡すと空の段落と画像を入力順に登録する()
    {
        using var context = NotionTestContext.ForPage();

        await context.Client.CreateRestaurantPageAsync("A", "test", Link, "2025-01-02", ["first", "second"]);

        AssertImages(context.Page, "first", "second");
    }
}
