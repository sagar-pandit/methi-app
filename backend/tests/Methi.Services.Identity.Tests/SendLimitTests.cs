using Methi.Services.Identity.Codes;

namespace Methi.Services.Identity.Tests;

public class SendLimitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    // No email yet.
    [InlineData(0)]
    // 60 seconds after the last one.
    [InlineData(60, 0)]
    [InlineData(1, 59)]
    [InlineData(0, 60)]
    // Four in the hour: only the last one counts.
    [InlineData(0, 60, 120, 180, 240)]
    // Five: an hour after the fifth last.
    [InlineData(3300, 60, 120, 180, 240, 300)]
    [InlineData(0, 60, 120, 180, 240, 3600)]
    // Both rules apply: the longer wait counts.
    [InlineData(50, 10, 120, 180, 240, 3590)]
    [InlineData(100, 10, 120, 180, 240, 3500)]
    public void The_wait_follows_from_the_last_five_emails(int expected, params int[] secondsAgo)
    {
        var sent = secondsAgo.Select(seconds => Now.AddSeconds(-seconds)).ToList();

        Assert.Equal(expected, SendLimit.SecondsToWait(sent, Now));
    }

    [Fact]
    public void A_part_of_a_second_counts_as_a_whole_one() =>
        Assert.Equal(1, SendLimit.SecondsToWait([Now.AddSeconds(-59.9)], Now));
}
