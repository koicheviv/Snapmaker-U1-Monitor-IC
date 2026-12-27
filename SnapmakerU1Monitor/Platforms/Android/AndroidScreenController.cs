using System;
using Android.App;
using Android.App.Admin;
using Android.Content;
using Android.Net.Wifi;
using Android.OS;
using Android.Views;
using Microsoft.Maui.ApplicationModel;

namespace SnapmakerU1Monitor;

public class AndroidScreenController
{
    private const long ScreenWakeTimeoutMilliseconds = 7000;
    private readonly Activity _activity;
    private readonly Context _appContext;

    private readonly PowerManager.WakeLock? _cpuWakeLock;
    private readonly PowerManager.WakeLock? _screenWakeLock;
    private readonly WifiManager.WifiLock? _wifiLock;

    private readonly DevicePolicyManager? _devicePolicyManager;
    private readonly ComponentName _adminComponent;

    public AndroidScreenController(Activity activity)
    {
        _activity = activity ?? throw new ArgumentNullException(nameof(activity));
        _appContext = activity.ApplicationContext ?? activity;

        PowerManager? powerManager =
            (PowerManager?)_appContext.GetSystemService(Context.PowerService);

        _cpuWakeLock = powerManager?.NewWakeLock(
            WakeLockFlags.Partial,
            "SnapmakerU1Monitor:Cpu");

        _screenWakeLock = powerManager?.NewWakeLock(
            WakeLockFlags.ScreenBright | WakeLockFlags.AcquireCausesWakeup,
            "SnapmakerU1Monitor:Screen");

        _screenWakeLock?.SetReferenceCounted(false);

        WifiManager? wifiManager =
            (WifiManager?)_appContext.GetSystemService(Context.WifiService);

        _wifiLock = wifiManager?.CreateWifiLock(
            Android.Net.WifiMode.Full,
            "SnapmakerU1Monitor:Wifi");

        _wifiLock?.SetReferenceCounted(false);

        _devicePolicyManager =
            (DevicePolicyManager?)_appContext.GetSystemService(Context.DevicePolicyService);

        _adminComponent = new ComponentName(
            _appContext,
            Java.Lang.Class.FromType(typeof(ScreenAdminReceiver)));
    }

    public void StartMonitoring()
    {
        try
        {
            if (_cpuWakeLock != null && !_cpuWakeLock.IsHeld)
            {
                _cpuWakeLock.Acquire();
            }

            if (_wifiLock != null && !_wifiLock.IsHeld)
            {
                _wifiLock.Acquire();
            }

            Diagnostics.Log("ANDROID WAKE LOCKS ACQUIRED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("StartMonitoring", ex);
        }
    }

    public void StopMonitoring()
    {
        try
        {
            if (_cpuWakeLock != null && _cpuWakeLock.IsHeld)
            {
                _cpuWakeLock.Release();
            }

            if (_wifiLock != null && _wifiLock.IsHeld)
            {
                _wifiLock.Release();
            }

            Diagnostics.Log("ANDROID WAKE LOCKS RELEASED");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("StopMonitoring", ex);
        }
    }

    public bool IsAdminEnabled()
    {
        return _devicePolicyManager != null &&
               _devicePolicyManager.IsAdminActive(_adminComponent);
    }

    public void RequestAdminActivation()
    {
        Intent intent = new Intent(DevicePolicyManager.ActionAddDeviceAdmin);

        intent.PutExtra(
            DevicePolicyManager.ExtraDeviceAdmin,
            _adminComponent);

        intent.PutExtra(
            DevicePolicyManager.ExtraAddExplanation,
            "Snapmaker U1 Monitor ще изключва екрана 15 минути след приключване на печата и ще го включва при започване на нов печат.");

        _activity.StartActivity(intent);
    }

    public void SetKeepScreenOn(bool keepOn)
    {
        // Window flags must be changed on Android's main/UI thread.
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => SetKeepScreenOn(keepOn));
            Diagnostics.Log(
                "KEEP_SCREEN_ON CHANGE MARSHALLED TO UI THREAD: " + keepOn);
            return;
        }

        try
        {
            Android.Views.Window? window = _activity.Window;
            if (window == null)
            {
                Diagnostics.Log("KEEP_SCREEN_ON CHANGE SKIPPED: WINDOW IS NULL");
                return;
            }

            if (keepOn)
            {
                window.AddFlags(WindowManagerFlags.KeepScreenOn);
            }
            else
            {
                // Clear KeepScreenOn explicitly so the OS can turn the display off.
                window.ClearFlags(WindowManagerFlags.KeepScreenOn);
                window.ClearFlags(
                    WindowManagerFlags.ShowWhenLocked |
                    WindowManagerFlags.DismissKeyguard |
                    WindowManagerFlags.TurnScreenOn);
            }

            // These Activity APIs were added in Android 8.1 (API 27).
            if (OperatingSystem.IsAndroidVersionAtLeast(27))
            {
                _activity.SetShowWhenLocked(keepOn);
                _activity.SetTurnScreenOn(keepOn);
            }

            Diagnostics.Log(
                keepOn
                    ? "WINDOW KEEP_SCREEN_ON SET ON UI THREAD"
                    : "WINDOW KEEP_SCREEN_ON CLEARED ON UI THREAD");
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("SetKeepScreenOn", ex);
        }
    }

    public void WakeScreen()
    {
        try
        {
            Android.Views.Window? window = _activity.Window;
            if (window == null)
            {
                Diagnostics.Log("SCREEN WAKE SKIPPED: WINDOW IS NULL");
                return;
            }

            if (_activity.IsFinishing)
            {
                Diagnostics.Log("SCREEN WAKE SKIPPED: ACTIVITY IS FINISHING");
                return;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(27))
            {
                // Android 8.1+: use the Activity APIs recommended by Android.
                // This can show the Activity over the lock screen, but does not
                // bypass a secure PIN, pattern, password or biometric lock.
                _activity.SetShowWhenLocked(true);
                _activity.SetTurnScreenOn(true);
                window.AddFlags(WindowManagerFlags.KeepScreenOn);
            }
            else
            {
                // Compatibility path for older Android versions such as LG G2.
                window.AddFlags(
                    WindowManagerFlags.KeepScreenOn |
                    WindowManagerFlags.ShowWhenLocked |
                    WindowManagerFlags.DismissKeyguard |
                    WindowManagerFlags.TurnScreenOn);
            }

            // Retain a short wake lock as an OEM fallback.
            if (_screenWakeLock != null)
            {
                if (_screenWakeLock.IsHeld)
                {
                    _screenWakeLock.Release();
                }

                _screenWakeLock.Acquire(ScreenWakeTimeoutMilliseconds);
            }

            Diagnostics.Log(
                "SCREEN WAKE REQUESTED; API=" +
                Build.VERSION.SdkInt);
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("WakeScreen", ex);
        }
    }

    public bool LockScreen()
    {
        if (!MainThread.IsMainThread)
        {
            Diagnostics.Log("SCREEN LOCK FAILED: LOCKNOW MUST RUN ON ANDROID UI THREAD");
            return false;
        }

        try
        {
            if (_devicePolicyManager == null)
            {
                Diagnostics.Log("SCREEN LOCK FAILED: DEVICE POLICY MANAGER IS NULL");
                return false;
            }

            if (!IsAdminEnabled())
            {
                Diagnostics.Log("SCREEN LOCK FAILED: DEVICE ADMIN NOT ENABLED");
                return false;
            }

            // ScreenAdminReceiver requests the force-lock policy.
            // Android may require strong authentication after this call.
            _devicePolicyManager.LockNow();
            Diagnostics.Log("SCREEN LOCKED VIA DEVICE ADMIN");
            return true;
        }
        catch (Exception ex)
        {
            Diagnostics.LogException("LockScreen", ex);
            return false;
        }
    }
}
