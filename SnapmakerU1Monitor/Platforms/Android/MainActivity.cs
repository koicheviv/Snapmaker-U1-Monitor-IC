using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Maui.Storage;

namespace SnapmakerU1Monitor
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        private const string WakeForPrintExtra = "wake_for_print";
        private const string LastObservedPrinterStateKey = "printer_last_observed_state";

        public static event Action? ActivityResumed;
        public static event Action? ActivityPaused;

        public static bool IsActivityResumed { get; private set; }
        private static MainActivity? Current { get; set; }

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            Current = this;
            ApplyPrintScreenState();
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            if (intent != null)
                SetIntent(intent);

            ApplyPrintScreenState();
        }

        public static void WakeDisplayForPrint()
        {
            MainActivity? activity = Current;
            if (activity == null || activity.IsFinishing)
            {
                Diagnostics.Log("SERVICE SCREEN WAKE: NO LIVE MAIN ACTIVITY");
                return;
            }

            activity.RunOnUiThread(() =>
            {
                try
                {
                    activity.ApplyPrintScreenState(forceWake: true);
                    Diagnostics.Log("SERVICE SCREEN WAKE APPLIED TO MAIN ACTIVITY");
                }
                catch (Exception ex)
                {
                    Diagnostics.LogException("MainActivity.WakeDisplayForPrint", ex);
                }
            });
        }

        private void ApplyPrintScreenState(bool forceWake = false)
        {
            try
            {
                string lastState = Preferences.Default.Get(
                    LastObservedPrinterStateKey,
                    string.Empty);
                bool printing = lastState.Equals(
                                    "printing",
                                    StringComparison.OrdinalIgnoreCase) ||
                                lastState.Equals(
                                    "paused",
                                    StringComparison.OrdinalIgnoreCase);
                Intent? currentIntent = Intent;
                bool wakeRequested =
                    forceWake || currentIntent?.GetBooleanExtra(WakeForPrintExtra, false) == true;
                bool keepScreenOn = printing || wakeRequested;

                if (keepScreenOn)
                {
                    Window?.AddFlags(
                        WindowManagerFlags.KeepScreenOn |
                        WindowManagerFlags.ShowWhenLocked |
                        WindowManagerFlags.TurnScreenOn);

                    if (OperatingSystem.IsAndroidVersionAtLeast(27))
                    {
                        SetShowWhenLocked(true);
                        SetTurnScreenOn(true);
                    }
                }
                else
                {
                    Window?.ClearFlags(
                        WindowManagerFlags.KeepScreenOn |
                        WindowManagerFlags.ShowWhenLocked |
                        WindowManagerFlags.TurnScreenOn);

                    if (OperatingSystem.IsAndroidVersionAtLeast(27))
                    {
                        SetShowWhenLocked(false);
                        SetTurnScreenOn(false);
                    }
                }

                if (wakeRequested && currentIntent?.HasExtra(WakeForPrintExtra) == true)
                    currentIntent.RemoveExtra(WakeForPrintExtra);

                Diagnostics.Log(
                    $"MAIN ACTIVITY PRINT SCREEN STATE: PRINTING={printing}; WAKE_REQUESTED={wakeRequested}; KEEP_SCREEN_ON={keepScreenOn}");
            }
            catch (Exception ex)
            {
                Diagnostics.LogException("MainActivity.ApplyPrintScreenState", ex);
            }
        }

        protected override void OnResume()
        {
            base.OnResume();

            Current = this;
            IsActivityResumed = true;
            ApplyPrintScreenState();
            ActivityResumed?.Invoke();
        }

        protected override void OnPause()
        {
            IsActivityResumed = false;
            ActivityPaused?.Invoke();

            base.OnPause();
        }

        protected override void OnDestroy()
        {
            if (ReferenceEquals(Current, this))
                Current = null;

            IsActivityResumed = false;
            base.OnDestroy();
        }
    }
}
