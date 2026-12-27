using SnapmakerU1Monitor;
using Xunit;

namespace SnapmakerU1Monitor.Tests;

public sealed class ScreenLockScheduleTests
{
    private static readonly DateTime StartUtc =
        new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PostPrintDeadline_IsExactlyFifteenMinutes()
    {
        Assert.Equal(StartUtc.AddMinutes(15),
            ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc));
    }

    [Fact]
    public void RetryDeadline_IsExactlyOneMinute()
    {
        Assert.Equal(StartUtc.AddMinutes(1),
            ScreenLockSchedule.GetRetryDeadlineUtc(StartUtc));
    }

    [Fact]
    public void ScreenRemainsOnBeforeInitialDeadline()
    {
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.True(ScreenLockSchedule.ShouldKeepScreenOn(
            deadline, StartUtc.AddMinutes(14).AddSeconds(59), retryPending: false));
    }

    [Fact]
    public void ScreenIsNotKeptOnAtOrAfterDeadline()
    {
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            deadline, deadline, retryPending: false));
    }

    [Fact]
    public void RetryWindowDoesNotReacquireKeepScreenOn()
    {
        DateTime retryDeadline = ScreenLockSchedule.GetRetryDeadlineUtc(
            ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc));

        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            retryDeadline, retryDeadline.AddSeconds(-57), retryPending: true));
    }

    [Fact]
    public void LockAttemptIsDueAtExactDeadline()
    {
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.True(ScreenLockSchedule.IsLockDue(deadline, deadline));
    }

    [Fact]
    public void LockAttemptIsNotDueBeforeDeadline()
    {
        DateTime deadline = ScreenLockSchedule.GetRetryDeadlineUtc(StartUtc);
        Assert.False(ScreenLockSchedule.IsLockDue(deadline, StartUtc.AddSeconds(59)));
    }

    [Fact]
    public void MissingDeadlineDoesNotRequestLockOrKeepScreenOn()
    {
        Assert.False(ScreenLockSchedule.IsLockDue(null, StartUtc));
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            null, StartUtc, retryPending: false));
    }
}
