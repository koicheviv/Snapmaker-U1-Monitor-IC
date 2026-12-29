using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using MauiPreferences = Microsoft.Maui.Storage.Preferences;
using MauiKeyboard = Microsoft.Maui.Keyboard;
#if ANDROID
using AndroidBitmap = Android.Graphics.Bitmap;
using AndroidBitmapFactory = Android.Graphics.BitmapFactory;
#endif

namespace SnapmakerU1Monitor;

public partial class MainPage : ContentPage
{
    private readonly PrinterService _printer = new();

    private readonly HttpClient _thumbnailClient = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    private const string PrinterIpKey = "printer_ip";
    private const string PrinterPortKey = "printer_port";
    private const int DefaultPrinterPort = 7125;

    private CancellationTokenSource? _updateCts;
    private Task? _updateTask;

    private bool _startupStarted;
    private bool _isBusy;
    private bool? _landscapeLayoutApplied;

    private string _thumbnailFilename = "";
    private ImageSource? _thumbnailSource;
    private DateTime _lastThumbnailAttempt = DateTime.MinValue;

    private string _lastLoggedState = "";
    private string _lastConnectionProblem = "";

    private int _updateCounter;

    private readonly ChamberCameraService _chamberCamera = new();
    private bool _versionCheckInProgress;
    private const string MonitorReleaseApiUrl =
        "https://api.github.com/repos/koicheviv/Snapmaker-U1-Monitor-IC/releases?per_page=100";
    private const string InstalledApkShaKey = "monitor_update_installed_apk_sha256";
    private const string InstalledApkVersionNameKey = "monitor_update_installed_version_name";
    private const string InstalledApkVersionCodeKey = "monitor_update_installed_version_code";
    private readonly SemaphoreSlim _cameraFrameGate = new(1, 1);
    private bool _cameraImageAIsVisible = true;
    private const string CameraPanelExpandedKey = "camera_panel_expanded";

    private CancellationTokenSource? _cameraMonitoringCts;
    private Task? _cameraMonitoringTask;
    private bool _cameraPanelExpanded;
    private bool _cameraPageVisible;
    private bool _cameraActivityResumed;
    private bool? _chamberLightOn;
    private bool _chamberLightCommandBusy;
    private string _lastCameraError = "";
    private string _lastCameraHeartbeatError = "";

#if ANDROID
    // These fields are only used by Android screen automation.
    private bool _initialPrinterStateHandled;
    private bool _printWasActive;
    private DateTime? _screenLockAtUtc;
    private bool _screenLockRetryPending;
    private bool _keepScreenOnReleased;
    private const string KeepScreenOnReleasedKey = "screen_keep_on_released";

    private AndroidScreenController? _screenController;
    private PrintNotificationManager? _printNotificationManager;
    private bool _screenAdminAlertShown;
#endif

    public MainPage()
    {
        InitializeComponent();
        ApplyLanguage();

#if ANDROID
        // Persist the idle-session latch so restarting the app cannot silently
        // restart the 15-minute KeepScreenOn period.
        _keepScreenOnReleased = MauiPreferences.Get(KeepScreenOnReleasedKey, false);
#endif

        _cameraPanelExpanded =
            MauiPreferences.Get(CameraPanelExpandedKey, false);
        CameraContent.IsVisible = _cameraPanelExpanded;
        CameraImageA.IsVisible = true;
        CameraImageB.IsVisible = false;
        _cameraImageAIsVisible = true;
        CameraToggleButton.Text = CameraToggleText();
        CameraRefreshButton.IsEnabled = _cameraPanelExpanded;
        CameraStatusLabel.Text = T("camera_waiting");
        CameraRefreshButton.Text = T("camera_refresh");
        CameraLightButton.Text = T("camera_light");

        SizeChanged += OnPageSizeChanged;

        string savedIp =
            MauiPreferences.Get(PrinterIpKey, "");

        int savedPort =
            MauiPreferences.Get(
                PrinterPortKey,
                DefaultPrinterPort);

        if (!string.IsNullOrWhiteSpace(savedIp))
        {
            _printer.BaseUrl =
                $"http://{savedIp}:{savedPort}";
        }

        Diagnostics.Log("APPLICATION STARTED");

        Diagnostics.Log(
            "PRINTER ADDRESS: " +
            (string.IsNullOrWhiteSpace(_printer.BaseUrl)
                ? "NOT CONFIGURED"
                : _printer.BaseUrl));

        Diagnostics.Log(
            "Log file: " + Diagnostics.GetLogFilePath());
    }

    // =====================================
    // RESPONSIVE PORTRAIT / LANDSCAPE LAYOUT
    // =====================================

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        ApplyResponsiveLayout();
    }

    private void ApplyResponsiveLayout()
    {
        if (Width <= 0 || Height <= 0)
            return;

        bool isLandscape = Width > Height;

        if (_landscapeLayoutApplied == isLandscape)
            return;

        _landscapeLayoutApplied = isLandscape;

        ResponsiveGrid.RowDefinitions.Clear();
        ResponsiveGrid.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            // Wide layout: status/job | progress | time/finish.
            ResponsiveGrid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            ResponsiveGrid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            ResponsiveGrid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });

            ResponsiveGrid.RowDefinitions.Add(
                new RowDefinition { Height = GridLength.Auto });
            ResponsiveGrid.RowDefinitions.Add(
                new RowDefinition { Height = GridLength.Auto });

            Grid.SetRow(StatusLabel, 0);
            Grid.SetColumn(StatusLabel, 0);

            Grid.SetRow(JobGrid, 1);
            Grid.SetColumn(JobGrid, 0);

            Grid.SetRow(PrintProgress, 0);
            Grid.SetColumn(PrintProgress, 1);

            Grid.SetRow(ProgressLabel, 1);
            Grid.SetColumn(ProgressLabel, 1);

            Grid.SetRow(TimeGrid, 0);
            Grid.SetColumn(TimeGrid, 2);

            Grid.SetRow(FinishGrid, 1);
            Grid.SetColumn(FinishGrid, 2);

            JobGrid.ColumnDefinitions[0].Width = new GridLength(76);
            JobThumbnail.WidthRequest = 68;
            JobThumbnail.HeightRequest = 68;
            JobLabel.FontSize = 14;

            StatusLabel.FontSize = 32;
            ProgressLabel.FontSize = 22;
            ElapsedTitleLabel.FontSize = 9;
            RemainingTitleLabel.FontSize = 9;
            ElapsedLabel.FontSize = 16;
            RemainingLabel.FontSize = 16;
            FinishTitleLabel.FontSize = 10;
            FinishTimeLabel.FontSize = 22;

            ResponsiveGrid.RowSpacing = 10;
            ResponsiveGrid.ColumnSpacing = 12;
            ResponsiveGrid.VerticalOptions = LayoutOptions.Center;
        }
        else
        {
            // Portrait layout: the familiar single-column arrangement.
            ResponsiveGrid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = GridLength.Star });

            for (int i = 0; i < 6; i++)
            {
                ResponsiveGrid.RowDefinitions.Add(
                    new RowDefinition { Height = GridLength.Auto });
            }

            Grid.SetRow(StatusLabel, 0);
            Grid.SetColumn(StatusLabel, 0);

            Grid.SetRow(JobGrid, 1);
            Grid.SetColumn(JobGrid, 0);

            Grid.SetRow(PrintProgress, 2);
            Grid.SetColumn(PrintProgress, 0);

            Grid.SetRow(ProgressLabel, 3);
            Grid.SetColumn(ProgressLabel, 0);

            Grid.SetRow(TimeGrid, 4);
            Grid.SetColumn(TimeGrid, 0);

            Grid.SetRow(FinishGrid, 5);
            Grid.SetColumn(FinishGrid, 0);

            JobGrid.ColumnDefinitions[0].Width = new GridLength(64);
            JobThumbnail.WidthRequest = 54;
            JobThumbnail.HeightRequest = 54;
            JobLabel.FontSize = 13;

            StatusLabel.FontSize = 34;
            ProgressLabel.FontSize = 19;
            ElapsedTitleLabel.FontSize = 9;
            RemainingTitleLabel.FontSize = 9;
            ElapsedLabel.FontSize = 16;
            RemainingLabel.FontSize = 16;
            FinishTitleLabel.FontSize = 10;
            FinishTimeLabel.FontSize = 21;

            ResponsiveGrid.RowSpacing = 6;
            ResponsiveGrid.ColumnSpacing = 14;
            ResponsiveGrid.VerticalOptions = LayoutOptions.Start;
        }

        Diagnostics.Log(
            isLandscape
                ? "LAYOUT CHANGED: LANDSCAPE"
                : "LAYOUT CHANGED: PORTRAIT");
    }

    // =====================================
    // STARTUP
    // =====================================

    protected override void OnAppearing()
    {
        base.OnAppearing();

        Diagnostics.Log("PAGE APPEARING");

#if ANDROID
        _cameraPageVisible = true;
        MainActivity.ActivityResumed += OnCameraActivityResumed;
        MainActivity.ActivityPaused += OnCameraActivityPaused;
        _cameraActivityResumed = MainActivity.IsActivityResumed;

        InitializeScreenController();

        if (_cameraActivityResumed)
            StartCameraMonitoring();
#endif

        if (!_startupStarted)
        {
            _startupStarted = true;
            _ = InitializeApplicationAsync();
        }
    }

    protected override void OnDisappearing()
    {
        Diagnostics.Log("PAGE DISAPPEARING");

#if ANDROID
        _cameraPageVisible = false;
        MainActivity.ActivityResumed -= OnCameraActivityResumed;
        MainActivity.ActivityPaused -= OnCameraActivityPaused;
        StopCameraMonitoring();
#endif

        // Existing printer status monitoring intentionally continues when the display sleeps.
        base.OnDisappearing();
    }

    private async Task InitializeApplicationAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_printer.BaseUrl))
            {
                ShowSetupRequired();

                bool configured =
                    await PromptForPrinterIpAsync();

                if (!configured)
                {
                    ShowSetupRequired();
                    return;
                }
            }

#if ANDROID
            await EnsurePrintNotificationPermissionAsync();
            StartPrinterForegroundService();
#endif

#if ANDROID
            if (MainActivity.IsActivityResumed)
                StartUpdateLoop();
#else
            StartUpdateLoop();
#endif
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "InitializeApplicationAsync",
                ex);

            ShowApplicationError(ex.Message);
        }
    }

    private void StartUpdateLoop()
    {
        if (string.IsNullOrWhiteSpace(_printer.BaseUrl))
            return;

        if (_updateTask != null && !_updateTask.IsCompleted)
            return;

        _updateCts?.Dispose();

        _updateCts = new CancellationTokenSource();

#if ANDROID
        // Keep the CPU and Wi-Fi awake only while the printer update loop runs.
        _screenController?.StartMonitoring();
#endif

        _updateTask =
            RunUpdateLoopAsync(_updateCts.Token);
    }

#if ANDROID

    private void InitializeScreenController()
    {
        try
        {
            var activity = Platform.CurrentActivity;

            if (activity == null)
                return;

            if (_screenController == null)
            {
                _screenController =
                    new AndroidScreenController(activity);

                _screenController.StartMonitoring();

                Diagnostics.Log(
                    "SCREEN CONTROLLER INITIALIZED");
            }
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "InitializeScreenController",
                ex);
        }
    }

    private void OnCameraActivityResumed()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _cameraActivityResumed = true;

            bool adminEnabled = _screenController?.IsAdminEnabled() ?? false;
            Diagnostics.Log("DEVICE ADMIN SCREEN LOCK ENABLED: " + adminEnabled);
            if (adminEnabled)
            {
                _screenAdminAlertShown = false;

                // If the 15-minute idle deadline already passed without Device Admin,
                // enabling it in Android Settings should lock immediately on return.
                if (_keepScreenOnReleased && _screenLockRetryPending)
                {
                    bool locked = _screenController?.LockScreen() ?? false;
                    if (locked)
                    {
                        _screenLockAtUtc = null;
                        _screenLockRetryPending = false;
                        Diagnostics.Log("SCREEN LOCKED AFTER DEVICE ADMIN WAS ENABLED");
                    }
                    else
                    {
                        Diagnostics.Log("IMMEDIATE SCREEN LOCK AFTER DEVICE ADMIN ENABLEMENT FAILED");
                    }
                }
            }

            StartCameraMonitoring();
            StartUpdateLoop();
        });
    }

    private void OnCameraActivityPaused()
    {
        _cameraActivityResumed = false;
        StopCameraMonitoring();

        // The foreground service takes over printer polling while the Activity
        // is paused. Cancel the UI-owned loop to avoid duplicate requests.
        _updateCts?.Cancel();
        Diagnostics.Log("UI PRINTER UPDATE LOOP PAUSE REQUESTED");
    }

    private void SetKeepScreenOnReleased(bool released)
    {
        if (_keepScreenOnReleased == released)
            return;

        _keepScreenOnReleased = released;
        MauiPreferences.Set(KeepScreenOnReleasedKey, released);
        Diagnostics.Log("KEEP_SCREEN_ON SESSION RELEASED: " + released);
    }

    private void StartCameraMonitoring()
    {
        if (!_cameraPanelExpanded ||
            !_cameraPageVisible ||
            !_cameraActivityResumed)
        {
            return;
        }

        if (_cameraMonitoringTask != null &&
            !_cameraMonitoringTask.IsCompleted)
        {
            return;
        }

        string printerIp = MauiPreferences.Get(PrinterIpKey, "");
        if (string.IsNullOrWhiteSpace(printerIp))
        {
            SetCameraWaitingStatus();
            return;
        }

        _cameraMonitoringCts?.Dispose();
        var cts = new CancellationTokenSource();
        _cameraMonitoringCts = cts;
        _cameraMonitoringTask = RunCameraMonitoringAsync(cts);

        Diagnostics.Log("CHAMBER CAMERA MONITORING STARTED");
    }

    private void StopCameraMonitoring()
    {
        CancellationTokenSource? cts = _cameraMonitoringCts;
        _cameraMonitoringCts = null;
        _cameraMonitoringTask = null;

        if (cts != null)
        {
            cts.Cancel();
            Diagnostics.Log("CHAMBER CAMERA MONITORING STOP REQUESTED");
        }
    }

    private async Task RunCameraMonitoringAsync(
        CancellationTokenSource cts)
    {
        try
        {
            await Task.WhenAll(
                RunCameraSnapshotLoopAsync(cts.Token),
                RunCameraHeartbeatLoopAsync(cts.Token));
        }
        catch (OperationCanceledException)
            when (cts.IsCancellationRequested)
        {
            // Expected when the panel collapses or the app leaves foreground.
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("RunCameraMonitoringAsync", ex);
        }
        finally
        {
            if (ReferenceEquals(_cameraMonitoringCts, cts))
            {
                _cameraMonitoringCts = null;
                _cameraMonitoringTask = null;
            }

            cts.Dispose();
            Diagnostics.Log("CHAMBER CAMERA MONITORING STOPPED");
        }
    }

    private async Task RunCameraSnapshotLoopAsync(
        CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await RefreshCameraSnapshotAsync(token);
            await Task.Delay(TimeSpan.FromMilliseconds(1500), token);
        }
    }

    private async Task RunCameraHeartbeatLoopAsync(
        CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                string printerIp =
                    MauiPreferences.Get(PrinterIpKey, "");

                await _chamberCamera.SendCameraHeartbeatAsync(
                    printerIp,
                    token);

                _lastCameraHeartbeatError = "";
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                string error = ex.Message;
                if (error != _lastCameraHeartbeatError)
                {
                    Diagnostics.LogException(
                        "Camera heartbeat",
                        ex);
                    _lastCameraHeartbeatError = error;
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(10), token);
        }
    }

    private async Task EnsurePrintNotificationPermissionAsync()
    {
        try
        {
            _printNotificationManager ??=
                new PrintNotificationManager();

            bool enabled =
                await _printNotificationManager.InitializeAsync();

            Diagnostics.Log(
                "PRINT NOTIFICATIONS ENABLED: " + enabled);
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "EnsurePrintNotificationPermissionAsync",
                ex);
        }
    }

    private void StartPrinterForegroundService()
    {
        try
        {
            var context = Android.App.Application.Context;
            var intent = new Android.Content.Intent(
                context,
                typeof(PrinterMonitorForegroundService));

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
                context.StartForegroundService(intent);
            else
                context.StartService(intent);

            Diagnostics.Log("PRINTER FOREGROUND SERVICE START REQUESTED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("StartPrinterForegroundService", ex);
        }
    }

    private async Task EnableScreenAutoLockAsync(
        bool showStatusWhenAlreadyEnabled = true)
    {
        try
        {
            if (_screenController == null)
                InitializeScreenController();

            if (_screenController == null)
            {
                await DisplayAlertAsync(
                    "Device Admin Auto-Lock",
                    "Android screen management is unavailable.",
                    "OK");
                return;
            }

            if (_screenController.IsAdminEnabled())
            {
                _screenAdminAlertShown = false;

                if (showStatusWhenAlreadyEnabled)
                {
                    await DisplayAlertAsync(
                        "Device Admin Auto-Lock",
                        "Device Admin is already enabled. After the 15-minute idle period, the monitor can request an immediate Android screen lock. If Device Admin is disabled, Android will use the phone's normal screen timeout.",
                        "OK");
                }

                return;
            }

            bool proceed = await DisplayAlertAsync(
                "Enable Device Admin Auto-Lock",
                "Enable Snapmaker U1 Monitor as a Device Admin so it can request an immediate screen lock after the 15-minute idle period. Without Device Admin, KeepScreenOn is still disabled at 15 minutes and Android uses the phone's normal screen timeout. Android may require your PIN, password or other strong authentication after an immediate lock.",
                "Continue",
                "Cancel");

            if (!proceed)
                return;

            _screenController.RequestAdminActivation();
            Diagnostics.Log("REQUESTING DEVICE ADMIN FROM SETTINGS");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("EnableScreenAutoLockAsync", ex);
            await DisplayAlertAsync(
                "Device Admin Auto-Lock",
                "Could not open the Android Device Admin screen. " + ex.Message,
                "OK");
        }
    }

#endif

    // =====================================
    // PRINTER SETTINGS
    // =====================================

    private async Task<bool> PromptForPrinterIpAsync(bool forceEnglish = false)
    {
        string savedIp =
            MauiPreferences.Get(PrinterIpKey, "");

        int savedPort =
            MauiPreferences.Get(
                PrinterPortKey,
                DefaultPrinterPort);

        string? ip = await DisplayPromptAsync(
            forceEnglish ? "Snapmaker U1 Monitor IC" : T("app_title"),
            forceEnglish
                ? "Enter the IP address of your Snapmaker U1.\n\nDefault Moonraker port: 7125.\nYou can change it later in Advanced Settings."
                : T("ip_prompt"),
            accept: forceEnglish ? "Save" : T("save"),
            cancel: forceEnglish ? "Cancel" : T("cancel"),
            placeholder: "192.168.100.13",
            maxLength: 253,
            initialValue: savedIp);

        if (ip == null)
            return false;

        ip = ip.Trim();

        if (ip.Contains("://") ||
            ip.Contains('/') ||
            ip.Contains(' ') ||
            Uri.CheckHostName(ip) == UriHostNameType.Unknown)
        {
            await DisplayAlertAsync(
                forceEnglish ? "Invalid address" : T("invalid_address_title"),
                forceEnglish
                    ? "Enter a valid IP address or printer hostname."
                    : T("invalid_address_message"),
                "OK");

            return false;
        }

        SavePrinterSettings(ip, savedPort);

        return true;
    }

    private void SavePrinterSettings(string ip, int port)
    {
        MauiPreferences.Set(PrinterIpKey, ip);
        MauiPreferences.Set(PrinterPortKey, port);

        _printer.BaseUrl = $"http://{ip}:{port}";

#if ANDROID
        if (_cameraPanelExpanded)
        {
            StopCameraMonitoring();
            StartCameraMonitoring();
        }
#endif

        _thumbnailFilename = "";
        _thumbnailSource = null;
        _lastThumbnailAttempt = DateTime.MinValue;

        _lastConnectionProblem = "";

        Diagnostics.Log(
            "PRINTER SETTINGS SAVED: " + _printer.BaseUrl);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = AppLocalization.Status("CONNECTING");
            StatusLabel.TextColor = Colors.Orange;

            JobLabel.Text = T("connecting");

            JobLabel.TextColor = Colors.White;
        });
    }

    private async Task ChangePrinterIpAsync()
    {
        // Settings is intentionally always English, regardless of app language.
        bool configured =
            await PromptForPrinterIpAsync(forceEnglish: true);

        if (configured)
            StartUpdateLoop();
    }

    private async Task ChangePrinterPortAsync()
    {
        int currentPort =
            MauiPreferences.Get(
                PrinterPortKey,
                DefaultPrinterPort);

        string? portText = await DisplayPromptAsync(
            "Advanced Settings",
            "Moonraker port:",
            accept: "Save",
            cancel: "Cancel",
            placeholder: "7125",
            maxLength: 5,
            keyboard: MauiKeyboard.Numeric,
            initialValue: currentPort.ToString());

        if (portText == null)
            return;

        if (!int.TryParse(portText, out int port) ||
            port < 1 ||
            port > 65535)
        {
            await DisplayAlertAsync(
                "Invalid port",
                "The port must be a number between 1 and 65535.",
                "OK");

            return;
        }

        string ip = MauiPreferences.Get(PrinterIpKey, "");

        if (string.IsNullOrWhiteSpace(ip))
        {
            await DisplayAlertAsync(
                "Missing IP address",
                "Enter the printer IP address first.",
                "OK");

            return;
        }

        SavePrinterSettings(ip, port);

        StartUpdateLoop();
    }

    private string T(string key) => AppLocalization.Get(key);

    private void ApplyLanguage()
    {
        Title = T("app_title");
        HeaderLabel.Text = T("app_title");
        // Keep the entry point to settings recognizable in every language.
        SettingsButton.Text = "SETTINGS";
        ElapsedTitleLabel.Text = T("elapsed_time");
        RemainingTitleLabel.Text = T("remaining_time");
        FinishTitleLabel.Text = T("expected_finish");
        FooterLabel.Text = T("footer");
        CameraToggleButton.Text = CameraToggleText();
        CameraStatusLabel.Text = T("camera_waiting");
        CameraRefreshButton.Text = T("camera_refresh");
        CameraFullscreenHintLabel.Text = T("camera_fullscreen_hint");
        CameraFullscreenWaitingLabel.Text = T("camera_waiting");
        CameraLightButton.Text = _chamberLightOn.HasValue
            ? (_chamberLightOn.Value ? T("camera_light_on") : T("camera_light_off"))
            : T("camera_light");

        if (JobLabel.Text == "No active print" ||
            JobLabel.Text == "Няма активен печат")
        {
            JobLabel.Text = T("no_active_print");
        }

        if (RemainingLabel.Text == "Calculating..." ||
            RemainingLabel.Text == "Изчисляване...")
        {
            RemainingLabel.Text = T("calculating");
        }

        // Обновяваме етикетите, без да прекъсваме мониторинга.
        if (StatusLabel.Text == "IDLE" ||
            StatusLabel.Text == "STANDBY" ||
            StatusLabel.Text == "ГОТОВ")
        {
            StatusLabel.Text = AppLocalization.Status("STANDBY");
        }
    }

    private async Task ChangeLanguageAsync()
    {
        // The language selector itself always remains in English.
        const string english = "English";
        const string bulgarian = "Bulgarian";

        string? choice = await DisplayActionSheetAsync(
            "Language",
            "Close",
            null,
            english,
            bulgarian);

        if (choice == english)
        {
            AppLocalization.SetLanguage("en");
        }
        else if (choice == bulgarian)
        {
            AppLocalization.SetLanguage("bg");
        }
        else
        {
            return;
        }

        ApplyLanguage();

        await DisplayAlertAsync(
            "Language",
            "Language preference saved.",
            "OK");
    }

    // =====================================
    // MANUAL OFFICIAL RELEASE CHECK
    // Runs only when the user selects Check version in SETTINGS.
    // =====================================

#if ANDROID
    private sealed class OfficialMonitorRelease
    {
        public string TagName { get; init; } = "";
        public string DownloadUrl { get; init; } = "";
        public string Sha256 { get; init; } = "";
        public long Size { get; init; }
    }

    private sealed class OfficialMonitorApkInfo
    {
        public string VersionName { get; init; } = "";
        public long VersionCode { get; init; }
    }

    private static HttpClient CreateMonitorUpdateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(90)
        };
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Snapmaker-U1-Monitor-IC");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    private static string JsonString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out JsonElement value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }

    private static bool JsonBoolean(JsonElement element, string propertyName, bool defaultValue)
    {
        return element.TryGetProperty(propertyName, out JsonElement value) &&
               (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
            ? value.GetBoolean()
            : defaultValue;
    }

    private static bool IsValidSha256(string value)
    {
        return value.Length == 64 && value.All(Uri.IsHexDigit);
    }

    private async Task<OfficialMonitorRelease> GetLatestOfficialMonitorReleaseAsync()
    {
        using HttpClient client = CreateMonitorUpdateHttpClient();
        using HttpResponseMessage response = await client.GetAsync(MonitorReleaseApiUrl);
        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("GitHub returned an unexpected Releases response.");

        // This repository also contains Spool Loader releases. Select only stable releases
        // that contain the Standard Android Monitor APK; test prereleases are never offered here.
        foreach (JsonElement release in document.RootElement.EnumerateArray())
        {
            bool isDraft = JsonBoolean(release, "draft", true);
            bool isPrerelease = JsonBoolean(release, "prerelease", false);
            if (isDraft || isPrerelease)
                continue;

            if (!release.TryGetProperty("assets", out JsonElement assets) ||
                assets.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement asset in assets.EnumerateArray())
            {
                string name = JsonString(asset, "name");
                bool standardMonitorApk =
                    name.StartsWith("Snapmaker-U1-Monitor-IC-Android-", StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);
                bool originalMonitorApk =
                    string.Equals(name, "Snapmaker-U1-Monitor-IC-Android.apk", StringComparison.OrdinalIgnoreCase);

                if (!standardMonitorApk && !originalMonitorApk)
                    continue;
                if (name.Contains("LG-G2", StringComparison.OrdinalIgnoreCase))
                    continue;

                string downloadUrl = JsonString(asset, "browser_download_url");
                string digest = JsonString(asset, "digest");
                long size = asset.TryGetProperty("size", out JsonElement sizeElement) &&
                            sizeElement.TryGetInt64(out long parsedSize)
                    ? parsedSize
                    : -1L;

                if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out Uri? uri) ||
                    uri.Scheme != Uri.UriSchemeHttps ||
                    !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("The official Monitor APK download URL is invalid.");
                }

                const string digestPrefix = "sha256:";
                if (!digest.StartsWith(digestPrefix, StringComparison.OrdinalIgnoreCase) ||
                    !IsValidSha256(digest.Substring(digestPrefix.Length)))
                {
                    throw new InvalidDataException("GitHub did not provide a valid SHA-256 for the official Monitor APK.");
                }

                if (size <= 0 || size > 150L * 1024L * 1024L)
                    throw new InvalidDataException("The official Monitor APK size is invalid.");

                return new OfficialMonitorRelease
                {
                    TagName = JsonString(release, "tag_name"),
                    DownloadUrl = downloadUrl,
                    Sha256 = digest.Substring(digestPrefix.Length).ToLowerInvariant(),
                    Size = size
                };
            }
        }

        throw new InvalidDataException(
            "No published stable Snapmaker U1 Monitor Standard Android APK was found in GitHub Releases.");
    }

    private static OfficialMonitorApkInfo GetInstalledMonitorApkInfo()
    {
        Android.Content.Context context = Android.App.Application.Context;
        Android.Content.PM.PackageManager packageManager =
            context.PackageManager ?? throw new InvalidOperationException("Android PackageManager is unavailable.");

        Android.Content.PM.PackageInfo? packageInfo = packageManager.GetPackageInfo(
            context.PackageName!,
            (Android.Content.PM.PackageInfoFlags)0);

        if (packageInfo == null)
            throw new InvalidDataException("Android could not read the installed Monitor package information.");

        string installedVersionName = packageInfo.VersionName ?? string.Empty;
        long versionCode;
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            versionCode = packageInfo.LongVersionCode;
        else
            versionCode = packageInfo.VersionCode;

        if (string.IsNullOrWhiteSpace(installedVersionName) || versionCode <= 0)
            throw new InvalidDataException("Android returned an invalid installed Monitor version.");

        return new OfficialMonitorApkInfo
        {
            VersionName = installedVersionName,
            VersionCode = versionCode
        };
    }

    private static string GetOrCreateInstalledMonitorApkSha256(
        string installedVersionName,
        long installedVersionCode)
    {
        string cachedSha = MauiPreferences.Get(InstalledApkShaKey, "");
        string cachedVersionName = MauiPreferences.Get(InstalledApkVersionNameKey, "");
        long cachedVersionCode = MauiPreferences.Get(InstalledApkVersionCodeKey, -1L);

        if (IsValidSha256(cachedSha) &&
            cachedVersionName == installedVersionName &&
            cachedVersionCode == installedVersionCode)
        {
            return cachedSha;
        }

        string? installedApkPath = Android.App.Application.Context.PackageCodePath;
        if (string.IsNullOrWhiteSpace(installedApkPath) || !File.Exists(installedApkPath))
            throw new IOException("Android could not locate the installed Monitor APK.");

        using FileStream apkStream = File.OpenRead(installedApkPath);
        string installedSha = Convert.ToHexString(SHA256.HashData(apkStream)).ToLowerInvariant();

        // The first manual check records the installed APK fingerprint locally.
        MauiPreferences.Set(InstalledApkShaKey, installedSha);
        MauiPreferences.Set(InstalledApkVersionNameKey, installedVersionName);
        MauiPreferences.Set(InstalledApkVersionCodeKey, installedVersionCode);
        return installedSha;
    }

    private async Task<OfficialMonitorApkInfo> DownloadAndInspectOfficialMonitorApkAsync(
        OfficialMonitorRelease release)
    {
        string temporaryApk = Path.Combine(
            FileSystem.CacheDirectory,
            "monitor-official-update-check.apk.tmp");

        if (File.Exists(temporaryApk))
            File.Delete(temporaryApk);

        try
        {
            using HttpClient client = CreateMonitorUpdateHttpClient();
            using HttpResponseMessage response = await client.GetAsync(
                release.DownloadUrl,
                HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            using Stream input = await response.Content.ReadAsStreamAsync();
            await using (var output = new FileStream(
                temporaryApk,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                byte[] buffer = new byte[16384];
                long totalBytes = 0;

                while (true)
                {
                    int count = await input.ReadAsync(buffer.AsMemory(0, buffer.Length));
                    if (count == 0)
                        break;

                    totalBytes += count;
                    if (totalBytes > release.Size ||
                        totalBytes > 150L * 1024L * 1024L)
                    {
                        throw new IOException("The downloaded APK is larger than the published file size.");
                    }

                    hash.AppendData(buffer, 0, count);
                    await output.WriteAsync(buffer.AsMemory(0, count));
                }

                await output.FlushAsync();

                if (totalBytes != release.Size)
                    throw new IOException("The downloaded APK size does not match GitHub asset metadata.");

                string actualSha = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
                if (!actualSha.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The downloaded APK SHA-256 does not match GitHub asset metadata.");
            }

            Android.Content.Context context = Android.App.Application.Context;
            Android.Content.PM.PackageManager packageManager =
                context.PackageManager ?? throw new InvalidOperationException("Android PackageManager is unavailable.");
            Android.Content.PM.PackageInfo? archiveInfo = packageManager.GetPackageArchiveInfo(
                temporaryApk,
                (Android.Content.PM.PackageInfoFlags)0);

            if (archiveInfo == null)
                throw new InvalidDataException("Android could not read the downloaded APK manifest.");
            if (!string.Equals(context.PackageName, archiveInfo.PackageName, StringComparison.Ordinal))
                throw new InvalidDataException("The downloaded APK is not Snapmaker U1 Monitor IC.");
            if (string.IsNullOrWhiteSpace(archiveInfo.VersionName))
                throw new InvalidDataException("The downloaded APK does not contain an application version.");

            long versionCode;
            if (OperatingSystem.IsAndroidVersionAtLeast(28))
                versionCode = archiveInfo.LongVersionCode;
            else
                versionCode = archiveInfo.VersionCode;

            if (versionCode <= 0)
                throw new InvalidDataException("The downloaded APK contains an invalid versionCode.");

            return new OfficialMonitorApkInfo
            {
                VersionName = archiveInfo.VersionName,
                VersionCode = versionCode
            };
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryApk))
                    File.Delete(temporaryApk);
            }
            catch (Exception cleanupError)
            {
                Diagnostics.LogException("Monitor update-check temporary APK cleanup", cleanupError);
            }
        }
    }

    private async Task CheckOfficialMonitorReleaseAsync()
    {
        if (_versionCheckInProgress)
            return;

        _versionCheckInProgress = true;
        try
        {
            Android.Widget.Toast.MakeText(
                Android.App.Application.Context,
                "Checking official Monitor release…",
                Android.Widget.ToastLength.Short)?.Show();

            OfficialMonitorApkInfo installed = await Task.Run(GetInstalledMonitorApkInfo);
            string installedSha = await Task.Run(() =>
                GetOrCreateInstalledMonitorApkSha256(installed.VersionName, installed.VersionCode));

            OfficialMonitorRelease release = await GetLatestOfficialMonitorReleaseAsync();

            if (installedSha.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                await DisplayAlertAsync(
                    "Snapmaker U1 Monitor IC",
                    "The installed APK SHA-256 matches the official stable release."
                    + Environment.NewLine + "Installed version: " + installed.VersionName
                    + " (" + installed.VersionCode + ")"
                    + Environment.NewLine + Environment.NewLine + "You are up to date.",
                    "Close");
                return;
            }

            OfficialMonitorApkInfo available =
                await DownloadAndInspectOfficialMonitorApkAsync(release);

            if (available.VersionCode > installed.VersionCode)
            {
                bool download = await DisplayAlertAsync(
                    "Monitor update available",
                    "Installed: " + installed.VersionName + " (" + installed.VersionCode + ")"
                    + Environment.NewLine + "Available: " + available.VersionName + " (" + available.VersionCode + ")"
                    + Environment.NewLine + "Release: " + release.TagName
                    + Environment.NewLine + Environment.NewLine
                    + "The official APK was downloaded to a temporary file and its size, SHA-256 and application identity were verified."
                    + Environment.NewLine + "Open the official GitHub download?",
                    "Download",
                    "Later");

                if (download)
                {
                    await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync(
                        new Uri(release.DownloadUrl));
                }
            }
            else
            {
                string message = available.VersionCode == installed.VersionCode
                    ? "Installed version: " + installed.VersionName + " (" + installed.VersionCode + ")"
                        + Environment.NewLine + "Latest stable release: " + available.VersionName + " (" + available.VersionCode + ")"
                        + Environment.NewLine + Environment.NewLine
                        + "No newer version is available. The installed and published APK fingerprints differ."
                    : "Installed version: " + installed.VersionName + " (" + installed.VersionCode + ")"
                        + Environment.NewLine + "Latest stable release: " + available.VersionName + " (" + available.VersionCode + ")"
                        + Environment.NewLine + Environment.NewLine
                        + "The installed version is newer. A downgrade will not be offered.";

                await DisplayAlertAsync("Snapmaker U1 Monitor IC", message, "Close");
            }
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("CheckOfficialMonitorReleaseAsync", ex);
            await DisplayAlertAsync(
                "Version check failed",
                "Could not verify the official Snapmaker U1 Monitor APK."
                + Environment.NewLine + ex.Message,
                "Close");
        }
        finally
        {
            _versionCheckInProgress = false;
        }
    }
#else
    private Task CheckOfficialMonitorReleaseAsync()
    {
        return DisplayAlertAsync(
            "Version check",
            "The official APK updater is available on Android.",
            "Close");
    }
#endif

#if ANDROID
    private static bool IsFullScreenPrintWakeEnabled() =>
        MauiPreferences.Get(
            PrinterMonitorForegroundService.FullScreenPrintWakeEnabledKey,
            true);

    private static bool IsFullScreenNotificationAccessAllowed()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(34))
            return true;

        var context = Android.App.Application.Context;
        var manager = context.GetSystemService(
            Android.Content.Context.NotificationService)
            as Android.App.NotificationManager;

        return manager?.CanUseFullScreenIntent() ?? false;
    }

    private static string GetFullScreenNotificationSettingLabel() =>
        IsFullScreenPrintWakeEnabled()
            ? "Full-screen print wake: Enabled"
            : "Full-screen print wake: Disabled";

    private async Task ToggleFullScreenPrintWakeAsync()
    {
        bool enabled = !IsFullScreenPrintWakeEnabled();
        MauiPreferences.Set(
            PrinterMonitorForegroundService.FullScreenPrintWakeEnabledKey,
            enabled);

        await DisplayAlertAsync(
            "Full-screen print wake",
            enabled
                ? "Full-screen print wake is enabled for new print notifications. Android may still show a regular high-priority notification when special access is not granted."
                : "Full-screen print wake is disabled. New print notifications will use the normal high-priority notification and its tap-to-open action.",
            "OK");

        Diagnostics.Log("FULL-SCREEN PRINT WAKE ENABLED: " + enabled);
    }

    private async Task ManageFullScreenNotificationAccessAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            await DisplayAlertAsync(
                "Full-screen notifications",
                "Android does not require separate full-screen notification access on this device.",
                "OK");
            return;
        }

        if (IsFullScreenNotificationAccessAllowed())
        {
            await DisplayAlertAsync(
                "Full-screen notifications",
                "Full-screen notification access is already allowed for Snapmaker U1 Monitor IC. You can turn full-screen print wake off from this app's Settings.",
                "OK");
            return;
        }

        try
        {
            var context = Android.App.Application.Context;
            var intent = new Android.Content.Intent(
                Android.Provider.Settings.ActionManageAppUseFullScreenIntent);
            intent.SetData(Android.Net.Uri.Parse($"package:{context.PackageName}"));
            intent.AddFlags(Android.Content.ActivityFlags.NewTask);
            context.StartActivity(intent);

            Diagnostics.Log("OPENED ANDROID FULL-SCREEN NOTIFICATION ACCESS SETTINGS");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "ManageFullScreenNotificationAccessAsync",
                ex);
            await DisplayAlertAsync(
                "Full-screen notifications",
                "Android could not open the full-screen notification access settings. Open Settings > Apps > Special app access > Full-screen notifications and allow Snapmaker U1 Monitor IC.",
                "OK");
        }
    }
#else
    private static string GetFullScreenNotificationSettingLabel() =>
        "Full-screen print wake: Android only";

    private Task ToggleFullScreenPrintWakeAsync() =>
        DisplayAlertAsync(
            "Full-screen print wake",
            "This setting is available only on Android.",
            "OK");

    private Task ManageFullScreenNotificationAccessAsync() =>
        DisplayAlertAsync(
            "Full-screen notifications",
            "This setting is available only on Android.",
            "OK");
#endif

    private async void OnSettingsClicked(
        object? sender,
        EventArgs e)
    {
        try
        {
            const string checkVersionOption = "Check version";
            const string helpOption = "Help / Troubleshooting";
            const string enableScreenAutoLockOption = "Enable Device Admin Auto-Lock";
            const string screenAutoLockEnabledOption = "Device Admin Auto-Lock: Enabled";
            string fullScreenNotificationOption = GetFullScreenNotificationSettingLabel();
            const string fullScreenNotificationAccessOption = "Manage full-screen notification access";
            const string changeIpOption = "Change printer IP";
            const string advancedPortOption = "Moonraker port (Advanced)";
            const string languageOption = "Language";

            InitializeScreenController();
            bool screenAdminEnabled = _screenController?.IsAdminEnabled() ?? false;
            string screenAutoLockOption = screenAdminEnabled
                ? screenAutoLockEnabledOption
                : enableScreenAutoLockOption;

            string? action = await DisplayActionSheetAsync(
                "SETTINGS",
                "Close",
                null,
                checkVersionOption,
                helpOption,
                fullScreenNotificationOption,
                fullScreenNotificationAccessOption,
                screenAutoLockOption,
                changeIpOption,
                advancedPortOption,
                languageOption);

            if (action == checkVersionOption)
            {
                await CheckOfficialMonitorReleaseAsync();
            }
            else if (action == helpOption)
            {
                await Navigation.PushModalAsync(new HelpPage());
            }
            else if (action == fullScreenNotificationOption)
            {
                await ToggleFullScreenPrintWakeAsync();
            }
            else if (action == fullScreenNotificationAccessOption)
            {
                await ManageFullScreenNotificationAccessAsync();
            }
            else if (action == enableScreenAutoLockOption ||
                     action == screenAutoLockEnabledOption)
            {
                await EnableScreenAutoLockAsync();
            }
            else if (action == changeIpOption)
            {
                await ChangePrinterIpAsync();
            }
            else if (action == advancedPortOption)
            {
                await ChangePrinterPortAsync();
            }
            else if (action == languageOption)
            {
                await ChangeLanguageAsync();
            }
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "OnSettingsClicked",
                ex);

            await DisplayAlertAsync(
                "Settings error",
                ex.Message,
                "OK");
        }
    }

    // =====================================
    // CONNECTION MESSAGES
    // =====================================

    private void ShowSetupRequired()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = AppLocalization.Status("SETUP");
            StatusLabel.TextColor = Colors.Orange;
            JobLabel.Text = T("setup_required_message");
            JobLabel.TextColor = Colors.White;
            RemainingLabel.Text = "--:--";
            FinishTimeLabel.Text = "--:--";
        });
    }

    private void ShowConnectionProblem(string details)
    {
        string message =
            T("offline_heading") + "\n\n" +
            T("offline_check_list") + "\n" +
            "• " + T("offline_wifi") + "\n" +
            "• " + T("offline_ip") + "\n" +
            "• " + T("offline_power") + "\n" +
            "• " + T("offline_port") + "\n\n" +
            T("offline_settings") + "\n\n" +
            T("details") + ": " + details;

        if (_lastConnectionProblem != message)
        {
            Diagnostics.Log(
                "PRINTER CONNECTION PROBLEM: " + message);

            _lastConnectionProblem = message;
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = AppLocalization.Status("OFFLINE");
            StatusLabel.TextColor = Color.FromArgb("#FF3333");

            JobLabel.Text = message;
            JobLabel.TextColor = Color.FromArgb("#FF9999");

            PrintProgress.Progress = 0;
            ProgressLabel.Text = "--";
            ElapsedLabel.Text = "--:--:--";
            RemainingLabel.Text = "--:--";
            FinishTimeLabel.Text = "--:--";
        });
    }

    private void ShowApplicationError(string details)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StatusLabel.Text = AppLocalization.Status("APP ERROR");
            StatusLabel.TextColor = Colors.Red;

            JobLabel.Text =
                T("app_error_message") + "\n\n" + details;

            JobLabel.TextColor = Colors.Red;
        });
    }

    // =====================================
    // CHAMBER CAMERA AND LIGHT
    // =====================================

    private string CameraToggleText()
    {
        return _cameraPanelExpanded
            ? T("camera_hide")
            : T("camera_show");
    }

    private void OnCameraToggleClicked(
        object? sender,
        EventArgs e)
    {
        _cameraPanelExpanded = !_cameraPanelExpanded;
        MauiPreferences.Set(
            CameraPanelExpandedKey,
            _cameraPanelExpanded);

        CameraContent.IsVisible = _cameraPanelExpanded;
        CameraToggleButton.Text = CameraToggleText();
        CameraRefreshButton.IsEnabled = _cameraPanelExpanded;

#if ANDROID
        if (_cameraPanelExpanded)
            StartCameraMonitoring();
        else
            StopCameraMonitoring();
#endif

        Diagnostics.Log(
            _cameraPanelExpanded
                ? "CHAMBER CAMERA PANEL EXPANDED"
                : "CHAMBER CAMERA PANEL COLLAPSED");
    }

    private void OnCameraImageFrameSizeChanged(
        object? sender,
        EventArgs e)
    {
        if (CameraImageFrame.Width <= 0)
            return;

        double targetHeight = CameraImageFrame.Width * 9.0 / 16.0;
        if (Math.Abs(CameraImageFrame.HeightRequest - targetHeight) > 1)
            CameraImageFrame.HeightRequest = targetHeight;
    }

    private void OnCameraFullscreenTapped(object? sender, TappedEventArgs e)
    {
        if (!_cameraPanelExpanded)
            return;

        ImageSource? currentImage = _cameraImageAIsVisible
            ? CameraImageA.Source
            : CameraImageB.Source;

        CameraFullscreenImage.Source = currentImage;
        CameraFullscreenWaitingLabel.IsVisible = currentImage == null;
        CameraFullscreenOverlay.IsVisible = true;

        Diagnostics.Log("CHAMBER CAMERA FULL-SCREEN VIEW OPENED");
    }

    private void OnCameraFullscreenCloseClicked(object? sender, EventArgs e)
    {
        CloseCameraFullscreen();
    }

    private void CloseCameraFullscreen()
    {
        if (!CameraFullscreenOverlay.IsVisible)
            return;

        CameraFullscreenOverlay.IsVisible = false;
        CameraFullscreenImage.Source = null;
        CameraFullscreenWaitingLabel.IsVisible = false;
        Diagnostics.Log("CHAMBER CAMERA FULL-SCREEN VIEW CLOSED");
    }

    protected override bool OnBackButtonPressed()
    {
        if (CameraFullscreenOverlay.IsVisible)
        {
            CloseCameraFullscreen();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void OnCameraRefreshClicked(
        object? sender,
        EventArgs e)
    {
#if ANDROID
        if (!_cameraPanelExpanded ||
            !_cameraPageVisible ||
            !_cameraActivityResumed)
        {
            return;
        }

        CancellationToken token =
            _cameraMonitoringCts?.Token ?? CancellationToken.None;

        await RefreshCameraSnapshotAsync(token);
#endif
    }

    private async void OnChamberLightClicked(
        object? sender,
        EventArgs e)
    {
        if (_chamberLightCommandBusy)
            return;

        bool targetState = _chamberLightOn != true;
        _chamberLightCommandBusy = true;
        CameraLightButton.IsEnabled = false;

        try
        {
            string printerIp = MauiPreferences.Get(PrinterIpKey, "");

            await _chamberCamera.SetChamberLightAsync(
                printerIp,
                targetState);

            _chamberLightOn = targetState;
            CameraLightButton.Text = targetState
                ? T("camera_light_on")
                : T("camera_light_off");
            CameraLightButton.BackgroundColor = targetState
                ? Color.FromArgb("#174C30")
                : Color.FromArgb("#292929");

            Diagnostics.Log(
                targetState
                    ? "CHAMBER LIGHT TURNED ON"
                    : "CHAMBER LIGHT TURNED OFF");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("OnChamberLightClicked", ex);

            await DisplayAlertAsync(
                T("camera_light_title"),
                T("camera_light_error") + Environment.NewLine + ex.Message,
                T("ok"));
        }
        finally
        {
            _chamberLightCommandBusy = false;
            CameraLightButton.IsEnabled = true;
        }
    }

    private async Task RefreshCameraSnapshotAsync(
        CancellationToken token)
    {
        await _cameraFrameGate.WaitAsync(token);

        try
        {
            string printerIp = MauiPreferences.Get(PrinterIpKey, "");
            if (string.IsNullOrWhiteSpace(printerIp))
            {
                SetCameraWaitingStatus();
                return;
            }

            byte[] imageBytes = await _chamberCamera.GetSnapshotAsync(
                printerIp,
                token);

            // Discard incomplete JPEGs silently; never replace the last good frame.
            if (!CameraFrameValidator.IsCompleteJpegFrame(imageBytes))
                return;

            byte[] decodedFrame = await Task.Run(
                () => DecodeCameraFrameOffUiThread(imageBytes),
                token);

            token.ThrowIfCancellationRequested();

            Image nextImage = _cameraImageAIsVisible
                ? CameraImageB
                : CameraImageA;
            Image previousImage = _cameraImageAIsVisible
                ? CameraImageA
                : CameraImageB;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested)
                    return;

                // Prepare the incoming frame in the hidden buffer.
                nextImage.Source = ImageSource.FromStream(
                    () => new MemoryStream(decodedFrame));
                nextImage.ZIndex = 2;
                previousImage.ZIndex = 1;
            });

            // Allow the hidden source to decode and measure before showing it.
            await Task.Delay(70, token);
            token.ThrowIfCancellationRequested();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested)
                    return;

                // Show the new frame first; the old frame remains behind it.
                nextImage.IsVisible = true;
                _cameraImageAIsVisible = ReferenceEquals(nextImage, CameraImageA);

                // Mirror each completed frame into the overlay while it is open.
                if (CameraFullscreenOverlay.IsVisible)
                {
                    CameraFullscreenImage.Source = nextImage.Source;
                    CameraFullscreenWaitingLabel.IsVisible = false;
                }
            });

            // Complete the swap even if monitoring is cancelled during this render interval.
            await Task.Delay(70);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                previousImage.IsVisible = false;
                CameraStatusLabel.IsVisible = false;
                _lastCameraError = "";
            });
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (ex.Message != _lastCameraError)
            {
                Diagnostics.LogException("RefreshCameraSnapshotAsync", ex);
                _lastCameraError = ex.Message;
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Keep the last successfully decoded frame visible.
                CameraStatusLabel.Text = T("camera_waiting");
                CameraStatusLabel.IsVisible = true;
            });
        }
        finally
        {
            _cameraFrameGate.Release();
        }
    }

    private void SetCameraWaitingStatus()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            CameraStatusLabel.Text = T("camera_waiting");
            CameraStatusLabel.IsVisible = true;
        });
    }

    private static byte[] DecodeCameraFrameOffUiThread(
        byte[] imageBytes)
    {
#if ANDROID
        // Decode once on a worker thread to reject incomplete or invalid JPEG frames.
        using AndroidBitmap? bitmap = AndroidBitmapFactory.DecodeByteArray(
            imageBytes,
            0,
            imageBytes.Length);

        if (bitmap == null)
            throw new InvalidDataException("The camera response is not a valid image.");

        return imageBytes;
#else
        return imageBytes;
#endif
    }

    // =====================================
    // UPDATE LOOP
    // =====================================

    private async Task RunUpdateLoopAsync(
        CancellationToken token)
    {
        Diagnostics.Log("UPDATE LOOP STARTED");

        try
        {
            while (!token.IsCancellationRequested)
            {
                await UpdatePrinterStatusAsync(token);

                await Task.Delay(3000, token);
            }
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
            Diagnostics.Log("UPDATE LOOP CANCELLED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "RunUpdateLoopAsync",
                ex);
        }
        finally
        {
#if ANDROID
            // Release both wake locks whenever monitoring stops or fails.
            _screenController?.StopMonitoring();

            // Clear the completed/cancelled UI loop. If the Activity resumed
            // while cancellation was still unwinding, restart it now.
            if (_updateCts != null && _updateCts.Token == token)
            {
                _updateCts.Dispose();
                _updateCts = null;
                _updateTask = null;
            }

            if (MainActivity.IsActivityResumed &&
                _startupStarted &&
                !string.IsNullOrWhiteSpace(_printer.BaseUrl))
            {
                MainThread.BeginInvokeOnMainThread(StartUpdateLoop);
            }
#endif
            Diagnostics.Log("UPDATE LOOP STOPPED");
        }
    }

    // =====================================
    // THUMBNAIL
    // =====================================

    private async Task<ImageSource?> LoadThumbnailAsync(
        string filename,
        CancellationToken token)
    {
        try
        {
            string baseUrl =
                _printer.BaseUrl.TrimEnd('/');

            string metadataUrl =
                $"{baseUrl}/server/files/metadata?filename={Uri.EscapeDataString(filename)}";

            string metadataJson =
                await _thumbnailClient.GetStringAsync(
                    metadataUrl,
                    token);

            using JsonDocument metadata =
                JsonDocument.Parse(metadataJson);

            JsonElement thumbnails =
                metadata.RootElement
                    .GetProperty("result")
                    .GetProperty("thumbnails");

            JsonElement selectedThumbnail = default;
            int bestSize = 0;

            foreach (JsonElement thumbnail in
                     thumbnails.EnumerateArray())
            {
                int width =
                    thumbnail.GetProperty("width").GetInt32();

                int height =
                    thumbnail.GetProperty("height").GetInt32();

                int size = width * height;

                if (width == 300 && height == 300)
                {
                    selectedThumbnail = thumbnail;
                    bestSize = size;
                    break;
                }

                if (size > bestSize)
                {
                    selectedThumbnail = thumbnail;
                    bestSize = size;
                }
            }

            if (bestSize == 0)
                return null;

            string relativePath =
                selectedThumbnail
                    .GetProperty("relative_path")
                    .GetString() ?? "";

            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            string encodedPath = string.Join(
                "/",
                relativePath.Split('/')
                    .Select(Uri.EscapeDataString));

            string thumbnailUrl =
                $"{baseUrl}/server/files/gcodes/{encodedPath}";

            byte[] imageBytes =
                await _thumbnailClient.GetByteArrayAsync(
                    thumbnailUrl,
                    token);

            token.ThrowIfCancellationRequested();

            Diagnostics.Log(
                $"THUMBNAIL LOADED: {filename}, {imageBytes.Length} bytes");

            return ImageSource.FromStream(
                () => new MemoryStream(imageBytes));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "LoadThumbnailAsync",
                ex);

            return null;
        }
    }

    // =====================================
    // PRINTER STATUS
    // =====================================

    private async Task UpdatePrinterStatusAsync(
        CancellationToken token)
    {
        if (_isBusy)
            return;

        _isBusy = true;

        var requestTimer = Stopwatch.StartNew();

        try
        {
            Diagnostics.Log("FOREGROUND PRINTER POLL STARTED");

            using JsonDocument doc =
                await _printer.GetPrinterStatusAsync(token);

            requestTimer.Stop();
            Diagnostics.Log(
                "FOREGROUND PRINTER POLL OK; ELAPSED_MS=" +
                requestTimer.ElapsedMilliseconds);

            token.ThrowIfCancellationRequested();

            if (!string.IsNullOrEmpty(_lastConnectionProblem))
            {
                Diagnostics.Log(
                    "PRINTER CONNECTION RESTORED");

                _lastConnectionProblem = "";
            }

            JsonElement status =
                doc.RootElement
                    .GetProperty("result")
                    .GetProperty("status");

            JsonElement printStats =
                status.GetProperty("print_stats");

            string state =
                printStats.GetProperty("state")
                    .GetString() ?? "idle";

#if ANDROID
            PrinterMonitorForegroundService.ObservePrinterState(state);
#endif

            string filename =
                printStats.GetProperty("filename")
                    .GetString() ?? "";

            string printMessage = "";

            if (printStats.TryGetProperty(
                "message",
                out JsonElement printMessageElement))
            {
                printMessage =
                    printMessageElement.GetString() ?? "";
            }

            double progress =
                status.GetProperty("display_status")
                    .GetProperty("progress")
                    .GetDouble();

            double elapsedSeconds =
                printStats.TryGetProperty(
                    "print_duration",
                    out JsonElement duration)
                    ? duration.GetDouble()
                    : 0;

            // Klipper webhooks.
            string webhooksState = "";
            string webhooksMessage = "";

            if (status.TryGetProperty(
                "webhooks",
                out JsonElement webhooks))
            {
                if (webhooks.TryGetProperty(
                    "state",
                    out JsonElement webhookState))
                {
                    webhooksState =
                        webhookState.GetString() ?? "";
                }

                if (webhooks.TryGetProperty(
                    "state_message",
                    out JsonElement webhookMessage))
                {
                    webhooksMessage =
                        webhookMessage.GetString() ?? "";
                }
            }

            bool klipperError =
                webhooksState.Equals(
                    "error",
                    StringComparison.OrdinalIgnoreCase);

            bool klipperShutdown =
                webhooksState.Equals(
                    "shutdown",
                    StringComparison.OrdinalIgnoreCase);

            bool printError =
                state.Equals(
                    "error",
                    StringComparison.OrdinalIgnoreCase);

            bool hasPrinterError =
                klipperError || klipperShutdown || printError;

            bool printerReady =
                string.IsNullOrWhiteSpace(webhooksState) ||
                webhooksState.Equals(
                    "ready",
                    StringComparison.OrdinalIgnoreCase);

            // Избираме показвания статус.
            string displayState;
            string errorMessage = "";

            if (klipperError || printError)
            {
                displayState = "ERROR";

                errorMessage =
                    !string.IsNullOrWhiteSpace(webhooksMessage)
                        ? webhooksMessage
                        : printMessage;

                if (string.IsNullOrWhiteSpace(errorMessage))
                    errorMessage = T("printer_reported_error");
            }
            else if (klipperShutdown)
            {
                displayState = "SHUTDOWN";

                errorMessage =
                    !string.IsNullOrWhiteSpace(webhooksMessage)
                        ? webhooksMessage
                        : T("klipper_shutdown");
            }
            else if (!printerReady)
            {
                displayState =
                    string.IsNullOrWhiteSpace(webhooksState)
                        ? "UNKNOWN"
                        : webhooksState.ToUpperInvariant();

                errorMessage = webhooksMessage;
            }
            else
            {
                displayState = state.ToUpperInvariant();
            }

            // =====================================
            // ELAPSED / REMAINING TIME
            // =====================================

            TimeSpan elapsedDuration =
                TimeSpan.FromSeconds(Math.Max(0, elapsedSeconds));

            string elapsedText =
                $"{(int)elapsedDuration.TotalHours:D2}:" +
                $"{elapsedDuration.Minutes:D2}:" +
                $"{elapsedDuration.Seconds:D2}";

            string remainingText = "--:--";
            string finishTimeText = "--:--";

            if ((state == "printing" || state == "paused") &&
                progress > 0.01 &&
                progress <= 1.0)
            {
                double remainingSeconds = Math.Max(
                    0,
                    elapsedSeconds * (1.0 - progress) / progress);

                TimeSpan remainingDuration =
                    TimeSpan.FromSeconds(remainingSeconds);

                remainingText =
                    $"{(int)remainingDuration.TotalHours:D2}:" +
                    $"{remainingDuration.Minutes:D2}:" +
                    $"{remainingDuration.Seconds:D2}";

                DateTime now = DateTime.Now;
                DateTime estimatedFinish = now.AddSeconds(remainingSeconds);

                finishTimeText =
                    state == "printing"
                        ? estimatedFinish.Date > now.Date
                            ? estimatedFinish.ToString("dd.MM HH:mm")
                            : estimatedFinish.ToString("HH:mm")
                        : T("paused");
            }
            else if (state == "complete")
            {
                remainingText = "00:00:00";
                finishTimeText = T("finished");
            }
            else if (state == "cancelled")
            {
                finishTimeText = T("cancelled");
            }
            else if (hasPrinterError)
            {
                finishTimeText = T("error");
            }

            // =====================================
            // SCREEN AUTOMATION
            // =====================================

#if ANDROID
            bool printIsActive =
                printerReady &&
                (state == "printing" || state == "paused");

            bool wakeScreen = false;
            bool keepScreenOn = false;
            bool lockScreen = false;

            if (!_initialPrinterStateHandled)
            {
                _initialPrinterStateHandled = true;

                if (printIsActive)
                {
                    _printWasActive = true;
                    SetKeepScreenOnReleased(false);
                    keepScreenOn = true;
                }
                else
                {
                    // Start a deterministic idle timer only if this idle session
                    // has not already released KeepScreenOn. The persisted latch
                    // survives app restarts and must not be reset by reopening.
                    _screenLockRetryPending = _keepScreenOnReleased;
                    DateTime initialIdleUtc = DateTime.UtcNow;
                    _screenLockAtUtc =
                        ScreenLockSchedule.GetInitialIdleDeadlineUtc(
                            initialIdleUtc,
                            _keepScreenOnReleased);

                    keepScreenOn = !_keepScreenOnReleased;

                    Diagnostics.Log(
                        _keepScreenOnReleased
                            ? "INITIAL IDLE STATE - PERSISTED KEEP_SCREEN_ON RELEASE RETAINED"
                            : "INITIAL NON-PRINTING STATE - 15 MINUTE TIMER STARTED");
                }
            }
            else if (printIsActive)
            {
                if (ScreenLockSchedule.ShouldWakeOnPrintStart(
                    _printWasActive,
                    printIsActive))
                {
                    wakeScreen = true;

                    Diagnostics.Log(
                        "NEW PRINT DETECTED - SCREEN WAKE REQUESTED");
                }

                _printWasActive = true;
                _screenLockAtUtc = null;
                _screenLockRetryPending = false;
                SetKeepScreenOnReleased(false);
                keepScreenOn = true;
            }
            else if (_printWasActive)
            {
                _printWasActive = false;
                _screenLockRetryPending = false;
                SetKeepScreenOnReleased(false);

                _screenLockAtUtc =
                    ScreenLockSchedule.GetPostPrintDeadlineUtc(DateTime.UtcNow);

                keepScreenOn = true;

                Diagnostics.Log(
                    "PRINT ENDED - 15 MINUTE TIMER STARTED");
            }
            else if (_screenLockAtUtc.HasValue)
            {
                DateTime screenNowUtc = DateTime.UtcNow;
                if (ScreenLockSchedule.IsLockDue(_screenLockAtUtc, screenNowUtc))
                {
                    lockScreen = true;
                }
                else
                {
                    // Once the first lock attempt is due, allow Android's own
                    // screen timeout during one-minute retries. Do not reacquire
                    // KeepScreenOn while Device Admin is unavailable or LockNow fails.
                    keepScreenOn = ScreenLockSchedule.ShouldKeepScreenOn(
                        false,
                        _screenLockAtUtc,
                        screenNowUtc,
                        _keepScreenOnReleased,
                        _screenLockRetryPending);
                }
            }

            if (_screenController == null)
                InitializeScreenController();

            if (wakeScreen)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    // Wake the display/Activity first, then explicitly hold
                    // the screen on for the duration of the active print.
                    _screenController?.WakeScreen();
                    _screenController?.SetKeepScreenOn(true);
                });

                // LG G2 already wakes correctly. Other Android phones
                // receive a local notification instead of relying only
                // on the screen-wake request.
                _printNotificationManager?.ShowPrintStarted(filename);
            }
            else if (keepScreenOn)
            {
                await MainThread.InvokeOnMainThreadAsync(
                    () => _screenController?.SetKeepScreenOn(true));
            }

            if (lockScreen)
            {
                // Release the KeepScreenOn request for the rest of this idle session.
                // This stays true even after a successful Device Admin LockNow().
                SetKeepScreenOnReleased(true);
                _screenLockRetryPending = true;

                // Stop both the 1.5-second snapshots and the 10-second
                // camera.start_monitor heartbeat as soon as the post-print
                // idle timer expires. The activity pause handler also stops
                // them when Android locks the display.
                StopCameraMonitoring();
                Diagnostics.Log(
                    "CAMERA MONITORING STOPPED: POST-PRINT TIMER EXPIRED");

                await MainThread.InvokeOnMainThreadAsync(
                    () => _screenController?.SetKeepScreenOn(false));

                bool adminEnabled =
                    await MainThread.InvokeOnMainThreadAsync(
                        () => _screenController?.IsAdminEnabled() ?? false);

                if (!adminEnabled)
                {
                    _screenLockAtUtc =
                        ScreenLockSchedule.GetRetryDeadlineUtc(DateTime.UtcNow);

                    Diagnostics.Log(
                        "SCREEN LOCK NOT REQUESTED: DEVICE ADMIN INACTIVE; NORMAL ANDROID SCREEN TIMEOUT");

                    if (!_screenAdminAlertShown)
                    {
                        _screenAdminAlertShown = true;
                        await MainThread.InvokeOnMainThreadAsync(async () =>
                            await DisplayAlertAsync(
                                "Device Admin Auto-Lock Is Not Enabled",
                                "The 15-minute post-print timer has expired, but Android Device Admin is not enabled. The screen can time out normally now, but automatic immediate locking requires Device Admin. Enable Device Admin Auto-Lock from Settings to request an immediate lock.",
                                "OK"));
                    }
                }
                else
                {
                    bool locked =
                        await MainThread.InvokeOnMainThreadAsync(
                            () => _screenController?.LockScreen() ?? false);

                    if (locked)
                    {
                        _screenLockAtUtc = null;
                        _screenLockRetryPending = false;
                        _screenAdminAlertShown = false;

                        Diagnostics.Log(
                            "SCREEN LOCKED AFTER 15 MINUTES");
                    }
                    else
                    {
                        _screenLockAtUtc =
                            ScreenLockSchedule.GetRetryDeadlineUtc(DateTime.UtcNow);

                        Diagnostics.Log(
                            "SCREEN LOCK FAILED - RETRY IN 1 MINUTE");
                    }
                }
            }

#endif

            // =====================================
            // THUMBNAIL
            // =====================================

            if (filename != _thumbnailFilename)
            {
                _thumbnailFilename = filename;
                _thumbnailSource = null;
                _lastThumbnailAttempt = DateTime.MinValue;
            }

            if (!string.IsNullOrWhiteSpace(filename) &&
                _thumbnailSource == null &&
                DateTime.UtcNow - _lastThumbnailAttempt
                    >= TimeSpan.FromSeconds(30))
            {
                _lastThumbnailAttempt = DateTime.UtcNow;

                _thumbnailSource =
                    await LoadThumbnailAsync(filename, token);
            }

            token.ThrowIfCancellationRequested();

            // =====================================
            // DIAGNOSTICS
            // =====================================

            string logSignature =
                $"{displayState}|{webhooksState}|{errorMessage}";

            if (logSignature != _lastLoggedState)
            {
                Diagnostics.Log(
                    $"PRINTER STATE: {displayState}; " +
                    $"KLIPPER: {webhooksState}; " +
                    $"PRINT: {state}; " +
                    $"PROGRESS: {progress:P0}");

                if (hasPrinterError)
                {
                    Diagnostics.Log(
                        "PRINTER ERROR MESSAGE: " +
                        errorMessage);
                }

                _lastLoggedState = logSignature;
            }

            _updateCounter++;

            if (_updateCounter >= 20)
            {
                _updateCounter = 0;

                long memoryBytes =
                    GC.GetTotalMemory(false);

                Diagnostics.Log(
                    $"MEMORY: {memoryBytes / 1024 / 1024} MB");
            }

            // =====================================
            // UI UPDATE
            // =====================================

            ImageSource? currentThumbnail =
                _thumbnailSource;

            string jobDisplayText;

            if (!string.IsNullOrWhiteSpace(errorMessage))
            {
                string printerErrorText =
                    $"{T("printer_error_prefix")}\n{errorMessage}";

                jobDisplayText = string.IsNullOrWhiteSpace(filename)
                    ? printerErrorText
                    : $"{filename}\n{printerErrorText}";
            }
            else
            {
                jobDisplayText = string.IsNullOrWhiteSpace(filename)
                    ? T("no_active_print")
                    : filename;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (token.IsCancellationRequested)
                    return;

                StatusLabel.Text = AppLocalization.Status(displayState);

                StatusLabel.TextColor = displayState switch
                {
                    "PRINTING" => Color.FromArgb("#00BFFF"),
                    "PAUSED" => Color.FromArgb("#FFB000"),
                    "COMPLETE" => Color.FromArgb("#00D66B"),
                    "CANCELLED" => Color.FromArgb("#FFB000"),
                    "ERROR" => Color.FromArgb("#FF3333"),
                    "SHUTDOWN" => Color.FromArgb("#FF3333"),
                    "STARTUP" => Color.FromArgb("#FFB000"),
                    "OFFLINE" => Color.FromArgb("#FF3333"),
                    _ => Color.FromArgb("#00D66B")
                };

                JobLabel.Text = jobDisplayText;

                JobLabel.TextColor =
                    hasPrinterError ||
                    displayState == "SHUTDOWN"
                        ? Color.FromArgb("#FF6666")
                        : Colors.White;

                JobThumbnail.Source = currentThumbnail;

                PrintProgress.Progress =
                    Math.Clamp(progress, 0, 1);

                ProgressLabel.Text =
                    $"{progress * 100:0}%";

                ElapsedLabel.Text = elapsedText;
                RemainingLabel.Text = remainingText;
                FinishTimeLabel.Text = finishTimeText;
            });
        }
        catch (OperationCanceledException)
            when (!token.IsCancellationRequested)
        {
            ShowConnectionProblem(
                T("connection_timeout"));
        }
        catch (OperationCanceledException)
        {
            // Нормално спиране.
        }
        catch (HttpRequestException ex)
        {
            ShowConnectionProblem(ex.Message);
        }
        catch (JsonException ex)
        {
            Diagnostics.LogException(
                "Invalid printer response",
                ex);

            ShowConnectionProblem(
                T("invalid_response") + " " + ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            ShowConnectionProblem(ex.Message);
        }
        catch (Exception ex)
        {
            Diagnostics.LogException(
                "UpdatePrinterStatusAsync",
                ex);

            ShowApplicationError(ex.Message);
        }
        finally
        {
            if (requestTimer.IsRunning)
            {
                requestTimer.Stop();
                Diagnostics.Log(
                    "FOREGROUND PRINTER POLL ENDED; ELAPSED_MS=" +
                    requestTimer.ElapsedMilliseconds);
            }

            _isBusy = false;
        }
    }
}
