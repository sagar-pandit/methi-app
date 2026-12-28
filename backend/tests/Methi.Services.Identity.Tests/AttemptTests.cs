using Methi.Services.Identity.Codes;

namespace Methi.Services.Identity.Tests;

public class AttemptTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly byte[] Right = [1, 2, 3];
    private static readonly byte[] Wrong = [1, 2, 4];

    [Fact]
    public void The_right_code_works_once()
    {
        var attempt = NewAttempt();

        Assert.Equal(CodeResult.Right, attempt.Try(Right, Start));
        Assert.Equal(CodeResult.Ended, attempt.Try(Right, Start));
        Assert.Equal(Start, attempt.UsedAt);
    }

    [Fact]
    public void After_four_wrong_tries_the_right_code_still_works()
    {
        var attempt = NewAttempt();

        Assert.All(Enumerable.Range(1, 4), _ => Assert.Equal(CodeResult.Wrong, attempt.Try(Wrong, Start)));

        Assert.Equal(CodeResult.Right, attempt.Try(Right, Start));
    }

    [Fact]
    public void The_fifth_wrong_try_ends_the_code()
    {
        var attempt = NewAttempt();
        for (var tries = 1; tries <= 4; tries++)
        {
            attempt.Try(Wrong, Start);
        }

        Assert.Equal(CodeResult.Ended, attempt.Try(Wrong, Start));
        Assert.Equal(CodeResult.Ended, attempt.Try(Right, Start));
        Assert.Equal((5, null), (attempt.WrongTries, attempt.UsedAt));
    }

    [Theory]
    [InlineData(599, CodeResult.Right)]
    [InlineData(600, CodeResult.Ended)]
    public void A_code_works_for_ten_minutes(int seconds, CodeResult expected) =>
        Assert.Equal(expected, NewAttempt().Try(Right, Start.AddSeconds(seconds)));

    [Fact]
    public void A_new_code_replaces_the_old_one_and_gives_five_new_tries()
    {
        var attempt = NewAttempt();
        for (var tries = 1; tries <= 5; tries++)
        {
            attempt.Try(Wrong, Start);
        }

        attempt.ReplaceCode([9, 9, 9], Start.AddMinutes(1));

        Assert.Equal(CodeResult.Wrong, attempt.Try(Right, Start.AddMinutes(1)));
        Assert.Equal(CodeResult.Right, attempt.Try([9, 9, 9], Start.AddMinutes(10)));
    }

    private static Attempt NewAttempt()
    {
        var attempt = Attempt.LogIn("asha@example.com", Start);
        attempt.ReplaceCode(Right, Start);
        return attempt;
    }
}
