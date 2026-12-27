using Android.App;
using Android.Content.PM;
using Android.OS;

namespace SnapmakerU1Monitor
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        public static event Action? ActivityResumed;
        public static event Action? ActivityPaused;

        public static bool IsActivityResumed { get; private set; }

        protected override void OnResume()
        {
            base.OnResume();

            IsActivityResumed = true;
            ActivityResumed?.Invoke();
        }

        protected override void OnPause()
        {
            IsActivityResumed = false;
            ActivityPaused?.Invoke();

            base.OnPause();
        }
    }
}
