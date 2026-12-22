using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class FileLogTests
{
    [Fact]
    public void WritesOneFilePerDayAndDeletesOldOnes()
    {
        using var temp = new TempFolder();
        var clock = new FakeClock();
        var log = new FileLog(temp.Path, clock);

        for (var day = 0; day < FileLog.FilesToKeep + 3; day++)
        {
            log.Write("first");
            log.Write("second");
            clock.Now = clock.Now.AddDays(1);
        }

        var files = Directory.GetFiles(temp.Path).Order().ToList();
        Assert.Equal(FileLog.FilesToKeep, files.Count);
        Assert.EndsWith("iconswap-2026-01-04.log", files[0]);
        Assert.Equal(["2026-01-04 12:00:00 first", "2026-01-04 12:00:00 second"], File.ReadAllLines(files[0]));
    }

    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
