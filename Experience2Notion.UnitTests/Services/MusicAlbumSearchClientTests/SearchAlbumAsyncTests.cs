using Experience2Notion.Services;
using Experience2Notion.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.MusicAlbumSearchClientTests;

public class SearchAlbumAsyncTests
{
    [Fact]
    public async Task 同名作品ではアーティストが一致して発売日が判明している最古の作品を選ぶ()
    {
        const string releases = """
            {"releases":[
              {"id":"other","title":"A","date":"1990","artist-credit":[{"name":"Y"}]},
              {"id":"missing","title":"A","artist-credit":[{"name":"X"}]},
              {"id":"later","title":"A","date":"2010","artist-credit":[{"name":"X"}]},
              {"id":"first","title":"A","date":"2001","artist-credit":[{"name":"X"}]}
            ]}
            """;
        var handler = new RecordingHttpHandler((OK, releases), (NotFound, ""));
        using var http = new HttpClient(handler);
        var client = new MusicAlbumSearchClient(NullLogger<MusicAlbumSearchClient>.Instance, http);

        var album = await client.SearchAlbumAsync("A", " x ");

        Assert.NotNull(album);
        Assert.Equal("first", album.Id);
        Assert.Equal("/release/first", handler.Calls[1].AbsolutePath);
    }

    [Fact]
    public async Task 発売日がなくジャケット取得が404でも画像なしのアルバムを返す()
    {
        const string releases = """{"releases":[{"id":"missing","title":"A","artist-credit":[{"name":"X"}]}]}""";
        using var http = new HttpClient(new RecordingHttpHandler((OK, releases), (NotFound, "")));
        var client = new MusicAlbumSearchClient(NullLogger<MusicAlbumSearchClient>.Instance, http);

        var album = await client.SearchAlbumAsync("A", "X");

        Assert.NotNull(album);
        Assert.Equal("missing", album.Id);
        Assert.Empty(album.ReleaseDate);
        Assert.Empty(album.Images);
    }
}
