namespace SnapmakerU1Monitor;

public static class ScreenLockSchedule
{
    public const int PostPrintDelayMinutes = 15;
    public const int RetryDelayMinutes = 1;

    public static DateTime GetPostPrintDeadlineUtc(DateTime nowUtc) =>
        nowUtc.AddMinutes(PostPrintDelayMinutes);

    public static DateTime GetRetryDeadlineUtc(DateTime nowUtc) =>
        nowUtc.AddMinutes(RetryDelayMinutes);

    // Cold idle startup is not a print-to-idle transition in this session.
    public static DateTime? GetColdStartIdleDeadlineUtc() => null;

    public static bool IsLockDue(DateTime? deadlineUtc, DateTime nowUtc) =>
        deadlineUtc.HasValue && nowUtc >= deadlineUtc.Value;

    public static bool ShouldWakeOnPrintStart(
        bool previousPrintWasActive,
        bool currentPrintIsActive) =>
        !previousPrintWasActive && currentPrintIsActive;

    public static bool ShouldKeepScreenOn(
        bool printIsActive,
        DateTime? deadlineUtc,
        DateTime nowUtc,
        bool keepScreenOnReleased,
        bool retryPending)
    {
        if (printIsActive)
            return true;

        return !keepScreenOnReleased &&
               !retryPending &&
               deadlineUtc.HasValue &&
               nowUtc < deadlineUtc.Value;
    }
}
