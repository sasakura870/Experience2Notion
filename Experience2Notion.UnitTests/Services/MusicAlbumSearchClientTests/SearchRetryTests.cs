using Experience2Notion.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Threading.Channels;
using static System.Net.HttpStatusCode;

namespace Experience2Notion.UnitTests.Services.MusicAlbumSearchClientTests;

public class SearchRetryTests
{
    private sealed class Clock : FakeTimeProvider
    {
        private readonly Channel<TimeSpan> _timers = Channel.CreateUnbounded<TimeSpan>();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            _timers.Writer.TryWrite(dueTime);
            return timer;
        }

        public async Task ExpectTimer(int seconds)
        {
            var delay = await _timers.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromSeconds(seconds), delay);
        }

        public async Task Tick(int seconds)
        {
            await ExpectTimer(seconds);
            Advance(TimeSpan.FromSeconds(seconds));
        }
    }

    private sealed class Handler(Clock clock, params HttpStatusCode[] results) : HttpMessageHandler
    {
        public List<DateTimeOffset> Starts { get; } = [];
        public RetryConditionHeaderValue? RetryAfter { get; init; }
        public string Body { get; init; } = """{"releases":[]}""";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("Experience2Notion/1.0 (https://github.com/sasakura870/Experience2Notion/issues)",
                request.Headers.UserAgent.ToString());
            var status = results[Starts.Count];
            Starts.Add(clock.GetUtcNow());
            var response = new HttpResponseMessage(status) { Content = new StringContent(Body) };
            if (status == ServiceUnavailable)
                response.Headers.RetryAfter = RetryAfter;
            return Task.FromResult(response);
        }
    }

    private static MusicAlbumSearchClient Create(HttpClient http, Clock clock)
        => new(NullLogger<MusicAlbumSearchClient>.Instance, http, clock);

    [Fact]
    public async Task 連続503は二回まで再試行して最後の503を送出する()
    {
        var clock = new Clock();
        var handler = new Handler(clock, ServiceUnavailable, ServiceUnavailable, ServiceUnavailable);
        using var http = new HttpClient(handler);
        var search = Create(http, clock).SearchAlbumAsync("A", "B");
        await clock.Tick(2);
        await clock.Tick(4);
        Assert.Equal(ServiceUnavailable, (await Assert.ThrowsAsync<HttpRequestException>(() => search)).StatusCode);
        Assert.Equal(3, handler.Starts.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task 指定時刻まで待って成功すると画像検索は一回だけ行う(bool absolute)
    {
        var clock = new Clock();
        var handler = new Handler(clock, ServiceUnavailable, OK, NotFound)
        {
            RetryAfter = absolute ? new(clock.GetUtcNow().AddSeconds(5)) : new(TimeSpan.FromSeconds(5)),
            Body = """{"releases":[{"id":"a","title":"A","artist-credit":[{"name":"B"}]}]}""",
        };
        using var http = new HttpClient(handler);
        var search = Create(http, clock).SearchAlbumAsync("A", "B");
        await clock.Tick(5);
        Assert.NotNull(await search);
        Assert.Equal(3, handler.Starts.Count);
    }

    [Fact]
    public async Task 累計待機が上限を超える場合は三回目を送らない()
    {
        var clock = new Clock();
        var handler = new Handler(clock, ServiceUnavailable, ServiceUnavailable) { RetryAfter = new(TimeSpan.FromSeconds(6)) };
        using var http = new HttpClient(handler);
        var search = Create(http, clock).SearchAlbumAsync("A", "B");
        await clock.Tick(6);
        Assert.Equal(ServiceUnavailable, (await Assert.ThrowsAsync<HttpRequestException>(() => search)).StatusCode);
        Assert.Equal(2, handler.Starts.Count);
    }

    [Fact]
    public async Task 並行検索と再試行が重なっても一秒間隔を守り候補なしなら空を返す()
    {
        var clock = new Clock();
        var handler = new Handler(clock, ServiceUnavailable, OK, OK, OK);
        using var http = new HttpClient(handler);
        var client = Create(http, clock);
        var searches = Task.WhenAll(Enumerable.Range(0, 3).Select(i => client.SearchAlbumAsync($"A{i}", "B")));
        // 最初の再試行タイマーと、別検索の送信タイマーが並行している。
        await clock.ExpectTimer(2);
        await clock.Tick(1);
        await clock.Tick(1);
        await clock.Tick(1);
        Assert.All(await searches.WaitAsync(TimeSpan.FromSeconds(5)), Assert.Null);
        Assert.Equal(4, handler.Starts.Count);
        for (var i = 1; i < handler.Starts.Count; i++)
            Assert.True(handler.Starts[i] - handler.Starts[i - 1] >= TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task 不正な要求は再送せず次の検索を実行できる()
    {
        var clock = new Clock();
        var handler = new Handler(clock, BadRequest, OK);
        using var http = new HttpClient(handler);
        var client = Create(http, clock);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.SearchAlbumAsync("A", "B"));
        Assert.Equal(BadRequest, error.StatusCode);
        var next = client.SearchAlbumAsync("C", "D");
        await clock.Tick(1);
        Assert.Null(await next);
    }
}
