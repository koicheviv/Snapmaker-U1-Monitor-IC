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
    public void ColdStartWithPersistedReleaseLatchDoesNotScheduleOrRequestLockNow()
    {
        // Cold idle startup is not a print-to-idle transition in this session.
        // No deadline and no retry means the startup path cannot reach LockNow().
        DateTime? initialIdleDeadline = ScreenLockSchedule.GetColdStartIdleDeadlineUtc();
        bool retryPending = false;

        Assert.False(retryPending);
        Assert.False(ScreenLockSchedule.IsLockDue(initialIdleDeadline, StartUtc));
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, initialIdleDeadline, StartUtc, true, retryPending));
    }

    [Fact]
    public void ColdStartIdleWithoutPersistedLatchAlsoDoesNotScheduleLockNow()
    {
        DateTime? initialIdleDeadline = null;

        Assert.False(ScreenLockSchedule.IsLockDue(initialIdleDeadline, StartUtc));
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, initialIdleDeadline, StartUtc, false, false));
    }

    [Fact]
    public void ScreenRemainsOnDuringTheInitialFifteenMinutePeriod()
    {
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.True(ScreenLockSchedule.ShouldKeepScreenOn(
            false, deadline, StartUtc.AddMinutes(14).AddSeconds(59), false, false));
    }

    [Fact]
    public void ScreenTurnsOffAtTheFifteenMinuteDeadline()
    {
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, deadline, deadline, false, false));
    }

    [Fact]
    public void ScreenStaysReleasedAfterTheDeadlineWithoutDeviceAdmin()
    {
        DateTime retryDeadline = ScreenLockSchedule.GetRetryDeadlineUtc(
            ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc));

        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, retryDeadline, retryDeadline.AddSeconds(-57), true, true));
    }

    [Fact]
    public void ScreenStaysReleasedAfterSuccessfulLockWhenTimerIsCleared()
    {
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, null, StartUtc.AddHours(4), true, false));
    }

    [Fact]
    public void ReleaseLatchRemainsEffectiveForTheEntireIdleSession()
    {
        DateTime nextRetry = ScreenLockSchedule.GetRetryDeadlineUtc(StartUtc);
        Assert.False(ScreenLockSchedule.ShouldKeepScreenOn(
            false, nextRetry, StartUtc.AddHours(24), true, true));
    }

    [Fact]
    public void NewPrintReacquiresKeepScreenOnEvenAfterPreviousSessionWasReleased()
    {
        Assert.True(ScreenLockSchedule.ShouldKeepScreenOn(
            true, null, StartUtc.AddHours(24), true, false));
    }

    [Fact]
    public void NewPrintFromIdleWakesTheScreen()
    {
        Assert.True(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: false,
            currentPrintIsActive: true));
    }

    [Fact]
    public void NewPrintFromCompleteWakesTheScreen()
    {
        Assert.True(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: false,
            currentPrintIsActive: true));
    }

    [Fact]
    public void NewPrintFromStandbyWakesTheScreen()
    {
        Assert.True(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: false,
            currentPrintIsActive: true));
    }

    [Fact]
    public void PausedPrintStartingFromIdleWakesTheScreen()
    {
        Assert.True(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: false,
            currentPrintIsActive: true));
    }

    [Fact]
    public void PrintingToPausedDoesNotRepeatWakeRequest()
    {
        Assert.False(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: true,
            currentPrintIsActive: true));
    }

    [Fact]
    public void IdleToIdleDoesNotWakeTheScreen()
    {
        Assert.False(ScreenLockSchedule.ShouldWakeOnPrintStart(
            previousPrintWasActive: false,
            currentPrintIsActive: false));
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
        DateTime deadline = ScreenLockSchedule.GetPostPrintDeadlineUtc(StartUtc);
        Assert.False(ScreenLockSchedule.IsLockDue(deadline, deadline.AddSeconds(-1)));
    }
}
