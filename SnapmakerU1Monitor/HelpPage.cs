using Microsoft.Maui.ApplicationModel;
#if ANDROID
using AndroidBuild = Android.OS.Build;
#endif

namespace SnapmakerU1Monitor;

public sealed class HelpPage : ContentPage
{
    private readonly Entry _modelEntry;
    private readonly Entry _softwareVersionEntry;

    public HelpPage()
    {
        Title = AppLocalization.Get("help_title");
        BackgroundColor = Color.FromArgb("#080808");
        Shell.SetNavBarIsVisible(this, false);

        _modelEntry = new Entry
        {
            Placeholder = AppLocalization.Get("help_model_placeholder"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#999999"),
            BackgroundColor = Color.FromArgb("#202020"),
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            ReturnType = ReturnType.Next
        };

        _softwareVersionEntry = new Entry
        {
            Placeholder = AppLocalization.Get("help_version_placeholder"),
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#999999"),
            BackgroundColor = Color.FromArgb("#202020"),
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            ReturnType = ReturnType.Search
        };

#if ANDROID
        // Prefill device and app details. Both fields remain editable by the user.
        _modelEntry.Text = string.Join(" ", new[]
        {
            AndroidBuild.Manufacturer,
            AndroidBuild.Brand,
            AndroidBuild.Model
        }.Where(value => !string.IsNullOrWhiteSpace(value))
         .Distinct(StringComparer.OrdinalIgnoreCase));

        _softwareVersionEntry.Text = string.Join(" | ", new[]
        {
            $"Android {AndroidBuild.VERSION.Release} (API {(int)AndroidBuild.VERSION.SdkInt})",
            $"App {AppInfo.Current.VersionString} (versionCode {AppInfo.Current.BuildString})"
        });
#endif

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(18, 18),
            Spacing = 12
        };

        content.Children.Add(Heading(AppLocalization.Get("help_title"), 24));
        content.Children.Add(Body(AppLocalization.Get("help_intro")));
        content.Children.Add(Heading(AppLocalization.Get("help_problem_title"), 18));
        content.Children.Add(Body(AppLocalization.Get("help_notifications")));
        content.Children.Add(Body(AppLocalization.Get("help_fullscreen")));
        content.Children.Add(Body(AppLocalization.Get("help_xiaomi")));
        content.Children.Add(Body(AppLocalization.Get("help_samsung")));
        content.Children.Add(Body(AppLocalization.Get("help_note")));
        content.Children.Add(Heading(AppLocalization.Get("help_search_title"), 18));
        content.Children.Add(_modelEntry);
        content.Children.Add(_softwareVersionEntry);

        var searchButton = new Button
        {
            Text = AppLocalization.Get("help_search_button"),
            BackgroundColor = Color.FromArgb("#1769AA"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold
        };
        searchButton.Clicked += OnSearchForDeviceHelpClicked;
        content.Children.Add(searchButton);

        var closeButton = new Button
        {
            Text = AppLocalization.Get("help_close"),
            BackgroundColor = Color.FromArgb("#292929"),
            TextColor = Colors.White
        };
        closeButton.Clicked += async (_, _) => await Navigation.PopModalAsync();
        content.Children.Add(closeButton);

        Content = new ScrollView
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Always
        };
    }

    private static Label Heading(string text, double fontSize) => new()
    {
        Text = text,
        TextColor = Colors.White,
        FontSize = fontSize,
        FontAttributes = FontAttributes.Bold
    };

    private static Label Body(string text) => new()
    {
        Text = text,
        TextColor = Color.FromArgb("#D2D2D2"),
        FontSize = 14,
        LineBreakMode = LineBreakMode.WordWrap
    };

    private async void OnSearchForDeviceHelpClicked(object? sender, EventArgs e)
    {
        string model = _modelEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(model))
        {
            await DisplayAlertAsync(
                AppLocalization.Get("help_search_required_title"),
                AppLocalization.Get("help_search_required_message"),
                AppLocalization.Get("help_close"));
            return;
        }

        string softwareVersion = _softwareVersionEntry.Text?.Trim() ?? "";
        string query = string.Join(" ", new[]
        {
            model,
            softwareVersion,
            "Android full-screen notifications Show on Lock screen app permission settings"
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
        string url = "https://www.google.com/search?q=" + Uri.EscapeDataString(query);

        await Launcher.OpenAsync(new Uri(url));
    }
}
