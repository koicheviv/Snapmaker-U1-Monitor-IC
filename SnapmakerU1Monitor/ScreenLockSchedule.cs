namespace SnapmakerU1Monitor;

public static class ScreenLockSchedule
{
    public const int PostPrintDelayMinutes = 15;
    public const int RetryDelayMinutes = 1;

    public static DateTime GetPostPrintDeadlineUtc(DateTime nowUtc) =>
        nowUtc.AddMinutes(PostPrintDelayMinutes);

    public static DateTime GetRetryDeadlineUtc(DateTime nowUtc) =>
        nowUtc.AddMinutes(RetryDelayMinutes);

    public static bool IsLockDue(DateTime? deadlineUtc, DateTime nowUtc) =>
        deadlineUtc.HasValue && nowUtc >= deadlineUtc.Value;

    public static bool ShouldKeepScreenOn(
        DateTime? deadlineUtc,
        DateTime nowUtc,
        bool retryPending) =>
        deadlineUtc.HasValue &&
        !retryPending &&
        nowUtc < deadlineUtc.Value;
}
