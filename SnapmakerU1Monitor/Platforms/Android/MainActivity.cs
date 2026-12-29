using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace SnapmakerU1Monitor
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        public static event Action? ActivityResumed;
        public static event Action? ActivityPaused;

        public static bool IsActivityResumed { get; private set; }
        private static MainActivity? Current { get; set; }

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            Current = this;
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
                    activity.Window?.AddFlags(
                        WindowManagerFlags.KeepScreenOn |
                        WindowManagerFlags.ShowWhenLocked |
                        WindowManagerFlags.TurnScreenOn);

                    if (OperatingSystem.IsAndroidVersionAtLeast(27))
                    {
                        activity.SetShowWhenLocked(true);
                        activity.SetTurnScreenOn(true);
                    }

                    Diagnostics.Log("SERVICE SCREEN WAKE APPLIED TO MAIN ACTIVITY");
                }
                catch (Exception ex)
                {
                    Diagnostics.LogException("MainActivity.WakeDisplayForPrint", ex);
                }
            });
        }

        protected override void OnResume()
        {
            base.OnResume();

            Current = this;
            IsActivityResumed = true;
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
