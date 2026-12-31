#if ANDROID
using System.Diagnostics;
using System.Text.Json;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Net.Wifi;
using Android.OS;
using Microsoft.Maui.Storage;

namespace SnapmakerU1Monitor;

/// <summary>
/// Keeps printer monitoring alive while the Activity is paused. The foreground
/// MainPage remains the sole poller while visible; this service takes over only
/// while the Activity is not resumed.
/// </summary>
[Service(
    Name = "com.companyname.snapmakeru1monitor.PrinterMonitorForegroundService",
    Exported = false,
    ForegroundServiceType = ForegroundService.TypeConnectedDevice)]
public sealed class PrinterMonitorForegroundService : Service
{
    private const string ChannelId = "snapmaker_printer_monitor";
    private const string PrintChannelId = "snapmaker_background_print_events";
    private const int NotificationId = 2101;
    private const int PrintNotificationId = 2102;
    public const string FullScreenPrintWakeEnabledKey = "full_screen_print_wake_enabled";
    private const string PrinterIpKey = "printer_ip";
    private const string PrinterPortKey = "printer_port";
    private const int DefaultPrinterPort = 7125;

    private readonly PrinterService _printer = new();
    private CancellationTokenSource? _monitorCts;
    private Task? _monitorTask;
    private PowerManager.WakeLock? _cpuWakeLock;
    private WifiManager.WifiLock? _wifiLock;

    public override void OnCreate()
    {
        base.OnCreate();
        CreateNotificationChannel();
        AcquireMonitoringLocks();
        Diagnostics.Log("FOREGROUND MONITOR SERVICE CREATED");
    }

    public override StartCommandResult OnStartCommand(
        Intent? intent,
        StartCommandFlags flags,
        int startId)
    {
        try
        {
            Notification notification = BuildNotification();
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                StartForeground(
                    NotificationId,
                    notification,
                    ForegroundService.TypeConnectedDevice);
            }
            else
            {
                StartForeground(NotificationId, notification);
            }

            StartMonitorLoop();
            Diagnostics.Log("FOREGROUND MONITOR SERVICE STARTED; START_STICKY");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("PrinterMonitorForegroundService.OnStartCommand", ex);
            StopSelf(startId);
        }

        return StartCommandResult.Sticky;
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override void OnTaskRemoved(Intent? rootIntent)
    {
        Diagnostics.Log("RECENTS TASK REMOVED - STOPPING BACKGROUND MONITOR SERVICE");

        // OnTaskRemoved is not called when the user simply presses Home.
        // Explicitly stop the sticky service when its launcher task is swiped away.
        if (OperatingSystem.IsAndroidVersionAtLeast(24))
            StopForeground(StopForegroundFlags.Remove);

        StopSelf();
        base.OnTaskRemoved(rootIntent);
    }

    public override void OnDestroy()
    {
        _monitorCts?.Cancel();
        ReleaseMonitoringLocks();
        Diagnostics.Log("FOREGROUND MONITOR SERVICE DESTROYED");
        base.OnDestroy();
    }

    private void CreateNotificationChannel()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            return;

        var manager = GetSystemService(NotificationService) as NotificationManager;
        if (manager == null)
            return;

        var channel = new NotificationChannel(
            ChannelId,
            "Printer monitoring",
            NotificationImportance.Low)
        {
            Description = "Keeps Snapmaker U1 printer monitoring active."
        };
        channel.SetShowBadge(false);
        manager.CreateNotificationChannel(channel);

        var printChannel = new NotificationChannel(
            PrintChannelId,
            "Printer print events",
            NotificationImportance.High)
        {
            Description = "Alerts when a new Snapmaker U1 print starts."
        };
        printChannel.EnableVibration(true);
        manager.CreateNotificationChannel(printChannel);
    }

    private Notification BuildNotification()
    {
        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(this, ChannelId)
            : new Notification.Builder(this);

        builder
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .SetContentTitle("Snapmaker U1 Monitor IC")
            .SetContentText("Monitoring Snapmaker U1 printer")
            .SetCategory(Notification.CategoryService)
            .SetOngoing(true)
            .SetOnlyAlertOnce(true);

        Intent? launchIntent = PackageManager?.GetLaunchIntentForPackage(
            PackageName ?? string.Empty);
        if (launchIntent != null)
        {
            launchIntent.SetFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
            PendingIntentFlags pendingFlags = PendingIntentFlags.UpdateCurrent;
            if (OperatingSystem.IsAndroidVersionAtLeast(23))
                pendingFlags |= PendingIntentFlags.Immutable;

            PendingIntent? pendingIntent = PendingIntent.GetActivity(
                this,
                NotificationId,
                launchIntent,
                pendingFlags);
            if (pendingIntent != null)
                builder.SetContentIntent(pendingIntent);
        }

        return builder.Build();
    }

    private void AcquireMonitoringLocks()
    {
        try
        {
            var power = GetSystemService(PowerService) as PowerManager;
            _cpuWakeLock = power?.NewWakeLock(
                WakeLockFlags.Partial,
                "SnapmakerU1Monitor:ServiceCpu");
            if (_cpuWakeLock != null && !_cpuWakeLock.IsHeld)
                _cpuWakeLock.Acquire();

            var wifi = GetSystemService(WifiService) as WifiManager;
            _wifiLock = wifi?.CreateWifiLock(
                Android.Net.WifiMode.Full,
                "SnapmakerU1Monitor:ServiceWifi");
            if (_wifiLock != null && !_wifiLock.IsHeld)
                _wifiLock.Acquire();

            Diagnostics.Log("FOREGROUND SERVICE CPU/WIFI LOCKS ACQUIRED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("Foreground service wake locks", ex);
        }
    }

    private void ReleaseMonitoringLocks()
    {
        try
        {
            if (_cpuWakeLock?.IsHeld == true)
                _cpuWakeLock.Release();
            if (_wifiLock?.IsHeld == true)
                _wifiLock.Release();
            _cpuWakeLock = null;
            _wifiLock = null;
            Diagnostics.Log("FOREGROUND SERVICE CPU/WIFI LOCKS RELEASED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("Release foreground service wake locks", ex);
        }
    }

    private void StartMonitorLoop()
    {
        if (_monitorTask != null && !_monitorTask.IsCompleted)
            return;

        _monitorCts?.Dispose();
        _monitorCts = new CancellationTokenSource();
        _monitorTask = RunMonitorLoopAsync(_monitorCts.Token);
    }

    private async Task RunMonitorLoopAsync(CancellationToken token)
    {
        Diagnostics.Log("BACKGROUND PRINTER MONITOR LOOP STARTED");

        try
        {
            while (!token.IsCancellationRequested)
            {
                // MainPage performs the normal status request while visible. This
                // service takes over only after Android pauses the Activity.
                if (!MainActivity.IsActivityResumed)
                    await PollPrinterInBackgroundAsync(token);

                await Task.Delay(TimeSpan.FromSeconds(3), token);
            }
        }
        catch (System.OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Expected when Android destroys the service.
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("Background printer monitor loop", ex);
        }

        Diagnostics.Log("BACKGROUND PRINTER MONITOR LOOP STOPPED");
    }

    private async Task PollPrinterInBackgroundAsync(CancellationToken token)
    {
        string ip = Preferences.Default.Get(PrinterIpKey, string.Empty);
        int port = Preferences.Default.Get(PrinterPortKey, DefaultPrinterPort);

        if (string.IsNullOrWhiteSpace(ip))
            return;

        _printer.BaseUrl = $"http://{ip}:{port}";
        var timer = Stopwatch.StartNew();

        try
        {
            using JsonDocument document = await _printer.GetPrinterStatusAsync(token);
            timer.Stop();

            JsonElement stateElement = document.RootElement
                .GetProperty("result")
                .GetProperty("status")
                .GetProperty("print_stats")
                .GetProperty("state");

            string state = stateElement.GetString() ?? "idle";
            JsonElement printStats = document.RootElement
                .GetProperty("result")
                .GetProperty("status")
                .GetProperty("print_stats");
            string filename = printStats.TryGetProperty("filename", out JsonElement filenameElement)
                ? filenameElement.GetString() ?? string.Empty
                : string.Empty;

            Diagnostics.Log(
                $"BACKGROUND PRINTER POLL OK; STATE={state}; ELAPSED_MS={timer.ElapsedMilliseconds}");

            ObservePrinterState(state, "FOREGROUND_SERVICE", filename);
        }
        catch (System.OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            timer.Stop();
            Diagnostics.Log(
                $"BACKGROUND PRINTER POLL FAILED; ELAPSED_MS={timer.ElapsedMilliseconds}; ERROR_TYPE={ex.GetType().FullName}; MESSAGE={ex.Message}");
        }
    }

    /// <summary>Called by MainPage for each successful foreground status response.</summary>
    public static void ObservePrinterState(string state)
    {
        ObservePrinterState(state, "MAIN_PAGE");
    }

    private static void ObservePrinterState(string state, string source, string filename = "")
    {
        if (string.IsNullOrWhiteSpace(state))
            return;

        string previous = Preferences.Default.Get("printer_last_observed_state", string.Empty);
        Preferences.Default.Set("printer_last_observed_state", state);

        if (source != "FOREGROUND_SERVICE" ||
            string.IsNullOrWhiteSpace(previous) ||
            IsActive(previous) ||
            !IsActive(state))
        {
            return;
        }

        Diagnostics.Log(
            $"BACKGROUND NEW PRINT DETECTED; PREVIOUS={previous}; CURRENT={state}; SOURCE={source}");

        ShowPrintStartedNotification(filename);
        WakeDisplayForNewPrint();
    }

    private static bool IsActive(string state) =>
        state.Equals("printing", StringComparison.OrdinalIgnoreCase) ||
        state.Equals("paused", StringComparison.OrdinalIgnoreCase);

    private static void ShowPrintStartedNotification(string filename)
    {
        try
        {
            Context context = Android.App.Application.Context;

            if (IsLgDevice())
            {
                Diagnostics.Log("BACKGROUND PRINT NOTIFICATION SKIPPED - LG DEVICE");
                return;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
                context.CheckSelfPermission(Android.Manifest.Permission.PostNotifications) != Android.Content.PM.Permission.Granted)
            {
                Diagnostics.Log("BACKGROUND PRINT NOTIFICATION SKIPPED - POST_NOTIFICATIONS NOT GRANTED");
                return;
            }

            var manager = context.GetSystemService(Context.NotificationService) as NotificationManager;
            if (manager == null)
                return;

            string text = string.IsNullOrWhiteSpace(filename)
                ? "A new print has started."
                : $"Print started: {filename}";

            // Keep the native builder used by the verified RC2 implementation.
            // NotificationCompat's nullable fluent return annotations caused
            // warning-as-error failures in the first RC3 attempt.
            var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
                ? new Notification.Builder(context, PrintChannelId)
                : new Notification.Builder(context);

            builder
                .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
                .SetContentTitle("Snapmaker U1 Monitor IC")
                .SetContentText(text)
                .SetStyle(new Notification.BigTextStyle().BigText(text))
                .SetAutoCancel(true)
                .SetCategory(Notification.CategoryEvent)
                .SetVisibility(NotificationVisibility.Public);

            if (!OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                builder.SetPriority((int)NotificationPriority.High);
                builder.SetDefaults(NotificationDefaults.Vibrate);
            }

            Intent launchIntent = new Intent(context, typeof(MainActivity));
            launchIntent.SetFlags(
                ActivityFlags.NewTask |
                ActivityFlags.SingleTop |
                ActivityFlags.ClearTop);
            launchIntent.PutExtra("wake_for_print", true);

            PendingIntentFlags pendingFlags = PendingIntentFlags.UpdateCurrent;
            if (OperatingSystem.IsAndroidVersionAtLeast(23))
                pendingFlags |= PendingIntentFlags.Immutable;

            PendingIntent? pendingIntent = PendingIntent.GetActivity(
                context,
                PrintNotificationId,
                launchIntent,
                pendingFlags);

            if (pendingIntent != null)
            {
                builder.SetContentIntent(pendingIntent);

                bool fullScreenWakeEnabled = Preferences.Default.Get(
                    FullScreenPrintWakeEnabledKey,
                    true);
                bool canUseFullScreenIntent = fullScreenWakeEnabled;

                if (fullScreenWakeEnabled &&
                    OperatingSystem.IsAndroidVersionAtLeast(34))
                {
                    canUseFullScreenIntent = manager.CanUseFullScreenIntent();
                }

                if (canUseFullScreenIntent)
                {
                    builder.SetFullScreenIntent(pendingIntent, true);
                    Diagnostics.Log("BACKGROUND PRINT FULL-SCREEN INTENT ATTACHED");
                }
                else if (fullScreenWakeEnabled)
                {
                    Diagnostics.Log("BACKGROUND PRINT FULL-SCREEN INTENT NOT ALLOWED - NORMAL NOTIFICATION FALLBACK");
                }
                else
                {
                    Diagnostics.Log("BACKGROUND PRINT FULL-SCREEN WAKE DISABLED BY USER - NORMAL NOTIFICATION");
                }
            }

            manager.Notify(PrintNotificationId, builder.Build());
            Diagnostics.Log("BACKGROUND PRINT START NOTIFICATION SENT: " + text);
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("Background print notification", ex);
        }
    }

    private static bool IsLgDevice()
    {
        string manufacturer = Build.Manufacturer ?? string.Empty;
        string brand = Build.Brand ?? string.Empty;

        return manufacturer.Contains("LGE", StringComparison.OrdinalIgnoreCase)
               || manufacturer.Equals("LG", StringComparison.OrdinalIgnoreCase)
               || brand.Equals("LG", StringComparison.OrdinalIgnoreCase)
               || brand.Equals("LGE", StringComparison.OrdinalIgnoreCase);
    }

    private static void WakeDisplayForNewPrint()
    {
        try
        {
            var power = Android.App.Application.Context.GetSystemService(PowerService) as PowerManager;
            using (var wakeLock = power?.NewWakeLock(
                WakeLockFlags.ScreenBright | WakeLockFlags.AcquireCausesWakeup,
                "SnapmakerU1Monitor:ServiceScreen"))
            {
                wakeLock?.Acquire(3000);
            }

            MainActivity.WakeDisplayForPrint();
            Diagnostics.Log("BACKGROUND SCREEN WAKE REQUESTED BY FOREGROUND SERVICE");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("Foreground service screen wake", ex);
        }
    }
}
#endif
