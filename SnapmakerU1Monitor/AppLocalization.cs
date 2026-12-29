using System.Collections.Generic;
using Microsoft.Maui.Storage;

namespace SnapmakerU1Monitor;

public static class AppLocalization
{
    private const string LanguagePreferenceKey = "app_language";

    private static string _language =
        Preferences.Get(LanguagePreferenceKey, "en");

    private static readonly Dictionary<string, string> English = new()
    {
        ["app_title"] = "Snapmaker U1 Monitor IC",
        ["settings"] = "SETTINGS",
        ["elapsed_time"] = "ELAPSED TIME",
        ["remaining_time"] = "TIME REMAINING",
        ["expected_finish"] = "ESTIMATED FINISH",
        ["footer"] = "Snapmaker U1 Monitor IC",
        ["no_active_print"] = "No active print",
        ["calculating"] = "Calculating...",
        ["screen_management"] = "Screen management",
        ["screen_management_message"] = "Enable Device Admin so the app can automatically lock the screen after 15 minutes. Android may require your PIN, pattern or password before biometric unlock is available again.",
        ["continue"] = "Continue",
        ["later"] = "Later",
        ["ip_prompt"] = "Enter the IP address of your Snapmaker U1.\n\nDefault Moonraker port: 7125.\nYou can change it later in Advanced Settings.",
        ["save"] = "Save",
        ["cancel"] = "Cancel",
        ["invalid_address_title"] = "Invalid address",
        ["invalid_address_message"] = "Enter a valid IP address or printer hostname.",
        ["ok"] = "OK",
        ["connecting"] = "Connecting to Snapmaker U1...",
        ["advanced_settings"] = "Advanced Settings",
        ["moonraker_port"] = "Moonraker port:",
        ["invalid_port_title"] = "Invalid port",
        ["invalid_port_message"] = "The port must be a number between 1 and 65535.",
        ["missing_ip_title"] = "Missing IP address",
        ["missing_ip_message"] = "Enter the printer IP address first.",
        ["close"] = "Close",
        ["change_ip"] = "Change printer IP",
        ["advanced_port"] = "Moonraker port (Advanced)",
        ["language"] = "Language",
        ["english"] = "English",
        ["bulgarian"] = "Bulgarian",
        ["language_changed"] = "Language preference saved.",
        ["settings_error"] = "Settings error",
        ["setup_required_message"] = "No printer configured.\n\nOpen SETTINGS and enter the Snapmaker U1 IP address.\n\nDefault Moonraker port: 7125.",
        ["offline_heading"] = "NO CONNECTION TO PRINTER",
        ["offline_check_list"] = "Please check:",
        ["offline_wifi"] = "The phone and printer are on the same Wi-Fi network.",
        ["offline_ip"] = "The printer IP address is correct.",
        ["offline_power"] = "The printer is powered on.",
        ["offline_port"] = "Moonraker is using port 7125 (unless changed in Advanced Settings).",
        ["offline_settings"] = "Open SETTINGS to review the connection settings.",
        ["details"] = "Details",
        ["app_error_message"] = "An application error occurred:",
        ["printer_reported_error"] = "The printer reported an error.",
        ["klipper_shutdown"] = "Klipper is in SHUTDOWN state.",
        ["paused"] = "PAUSED",
        ["finished"] = "FINISHED",
        ["cancelled"] = "CANCELLED",
        ["error"] = "ERROR",
        ["printer_error_prefix"] = "Printer message:",
        ["connection_timeout"] = "The connection timed out after 5 seconds.",
        ["invalid_response"] = "The printer returned data in an unexpected format:",
        ["camera_title"] = "CAMERA",
        ["camera_refresh"] = "↻ REFRESH",
        ["camera_show"] = "SHOW",
        ["camera_hide"] = "HIDE",
        ["camera_waiting"] = "Camera offline / waiting",
        ["camera_light_on"] = "💡 LIGHT ON",
        ["camera_light"] = "💡 LIGHT",
        ["camera_light_off"] = "💡 LIGHT OFF",
        ["camera_light_title"] = "Chamber light",
        ["camera_light_error"] = "Unable to change chamber light.",
        ["camera_fullscreen_hint"] = "Tap image for full screen",
        ["help_title"] = "Help / Troubleshooting",
        ["help_intro"] = "When a new print starts while the app is in the background, Android is asked to wake the display and show Snapmaker U1 Monitor IC over the lock screen. The exact permission names depend on the phone maker and software version.",
        ["help_problem_title"] = "If the screen does not wake or the app stays behind the lock screen",
        ["help_notifications"] = "1. Allow notifications: Settings > Apps > Snapmaker U1 Monitor IC > Notifications > Allow. Also allow notifications to appear on the lock screen.",
        ["help_fullscreen"] = "2. Android 14 and newer: Settings > Apps > Special app access > Full-screen notifications / Manage full-screen intents > Snapmaker U1 Monitor IC > Allow. The wording can vary; search Settings for “full screen”.",
        ["help_xiaomi"] = "3. Xiaomi / Redmi / POCO: Settings > Privacy protection > Other permissions > Snapmaker U1 Monitor IC > Show on Lock screen > Allow. On some versions, open Apps > Manage apps first, then the app's Other permissions.",
        ["help_samsung"] = "4. Samsung Galaxy: Settings > Apps > ⋮ > Special access, then look for Full-screen alerts / Full-screen notifications. Also open Snapmaker U1 Monitor IC > Notifications and allow lock-screen notifications.",
        ["help_note"] = "Settings paths vary by model, region, Android version and One UI / HyperOS version. If a menu is missing, do not change unrelated permissions. Search for the exact phone model and software version below.",
        ["help_search_title"] = "Find the setting for your exact phone model",
        ["help_model_placeholder"] = "Phone brand and exact model (e.g. Galaxy S26 Ultra)",
        ["help_version_placeholder"] = "Android / One UI / HyperOS version (optional)",
        ["help_search_button"] = "Search the web for my phone",
        ["help_search_required_title"] = "Phone model needed",
        ["help_search_required_message"] = "Enter the phone brand and exact model first.",
        ["help_close"] = "Close",
    };

    private static readonly Dictionary<string, string> Bulgarian = new()
    {
        ["app_title"] = "Snapmaker U1 Monitor IC",
        ["settings"] = "SETTINGS",
        ["elapsed_time"] = "ИЗМИНАЛО ВРЕМЕ",
        ["remaining_time"] = "ОСТАВАЩО ВРЕМЕ",
        ["expected_finish"] = "ОЧАКВАН КРАЙ НА ПЕЧАТА",
        ["footer"] = "Snapmaker U1 Monitor IC",
        ["no_active_print"] = "Няма активен печат",
        ["calculating"] = "Изчисляване...",
        ["screen_management"] = "Управление на дисплея",
        ["screen_management_message"] = "Включи администраторското разрешение, за да може приложението автоматично да заключва екрана 15 минути след края на печата. След заключване Android може да изисква PIN, шаблон или парола преди отново да разреши отключване с биометрия.",
        ["continue"] = "Продължи",
        ["later"] = "По-късно",
        ["ip_prompt"] = "Въведи IP адреса на Snapmaker U1.\n\nСтандартен Moonraker порт: 7125.\nМожеш да го промениш по-късно от Разширени настройки.",
        ["save"] = "Save",
        ["cancel"] = "Cancel",
        ["invalid_address_title"] = "Невалиден адрес",
        ["invalid_address_message"] = "Въведи валиден IP адрес или име на принтера.",
        ["ok"] = "OK",
        ["connecting"] = "Свързване със Snapmaker U1...",
        ["advanced_settings"] = "Advanced Settings",
        ["moonraker_port"] = "Moonraker port:",
        ["invalid_port_title"] = "Невалиден порт",
        ["invalid_port_message"] = "Портът трябва да е число между 1 и 65535.",
        ["missing_ip_title"] = "Липсва IP адрес",
        ["missing_ip_message"] = "Първо въведи IP адреса на принтера.",
        ["close"] = "Close",
        ["change_ip"] = "Change printer IP",
        ["advanced_port"] = "Moonraker port (Advanced)",
        ["language"] = "Language",
        ["english"] = "English",
        ["bulgarian"] = "Bulgarian",
        ["language_changed"] = "Language preference saved.",
        ["settings_error"] = "Settings error",
        ["setup_required_message"] = "Няма настроен принтер.\n\nОтвори НАСТРОЙКИ и въведи IP адреса на Snapmaker U1.\n\nСтандартен Moonraker порт: 7125.",
        ["offline_heading"] = "НЯМА ВРЪЗКА С ПРИНТЕРА",
        ["offline_check_list"] = "Провери следното:",
        ["offline_wifi"] = "Телефонът и принтерът са в една Wi-Fi мрежа.",
        ["offline_ip"] = "IP адресът на принтера е правилен.",
        ["offline_power"] = "Принтерът е включен.",
        ["offline_port"] = "Moonraker използва порт 7125 (освен ако не е променен в Разширени настройки).",
        ["offline_settings"] = "Отвори НАСТРОЙКИ, за да провериш връзката.",
        ["details"] = "Технически подробности",
        ["app_error_message"] = "Възникна грешка в приложението:",
        ["printer_reported_error"] = "Принтерът съобщава за грешка.",
        ["klipper_shutdown"] = "Klipper е в състояние SHUTDOWN.",
        ["paused"] = "ПАУЗА",
        ["finished"] = "ЗАВЪРШЕН",
        ["cancelled"] = "ОТКАЗАН",
        ["error"] = "ГРЕШКА",
        ["printer_error_prefix"] = "Съобщение от принтера:",
        ["connection_timeout"] = "Връзката изтече след 5 секунди.",
        ["invalid_response"] = "Принтерът върна данни в неочакван формат:",
        ["camera_title"] = "КАМЕРА",
        ["camera_refresh"] = "↻ ОБНОВИ",
        ["camera_show"] = "ПОКАЖИ",
        ["camera_hide"] = "СКРИЙ",
        ["camera_waiting"] = "Камерата не е достъпна / изчакване",
        ["camera_light_on"] = "💡 ЛАМПА ВКЛ.",
        ["camera_light"] = "💡 ЛАМПА",
        ["camera_light_off"] = "💡 ЛАМПА ИЗКЛ.",
        ["camera_light_title"] = "Осветление",
        ["camera_light_error"] = "Неуспешна промяна на осветлението.",
        ["camera_fullscreen_hint"] = "Докосни изображението за цял екран",
        ["help_title"] = "Помощ / Отстраняване на проблеми",
        ["help_intro"] = "Когато започне нов печат и приложението е на заден план, Android получава заявка да събуди дисплея и да покаже Snapmaker U1 Monitor IC върху заключения екран. Точните имена на разрешенията зависят от производителя и версията на системата.",
        ["help_problem_title"] = "Ако екранът не светва или приложението остава зад заключения екран",
        ["help_notifications"] = "1. Разреши известията: Settings > Apps > Snapmaker U1 Monitor IC > Notifications > Allow. Разреши и показването на известия върху заключения екран.",
        ["help_fullscreen"] = "2. Android 14 и по-нов: Settings > Apps > Special app access > Full-screen notifications / Manage full-screen intents > Snapmaker U1 Monitor IC > Allow. Името може да е различно; потърси „full screen“ в Settings.",
        ["help_xiaomi"] = "3. Xiaomi / Redmi / POCO: Settings > Privacy protection > Other permissions > Snapmaker U1 Monitor IC > Show on Lock screen > Allow. При някои версии първо отвори Apps > Manage apps, после Other permissions на приложението.",
        ["help_samsung"] = "4. Samsung Galaxy: Settings > Apps > ⋮ > Special access и потърси Full-screen alerts / Full-screen notifications. Отвори и Snapmaker U1 Monitor IC > Notifications и разреши известията на заключения екран.",
        ["help_note"] = "Пътят в настройките се различава според модела, региона, Android и версията на One UI / HyperOS. Ако липсва дадено меню, не променяй несвързани разрешения. Потърси точния модел и версията на системата по-долу.",
        ["help_search_title"] = "Намери настройката за точния модел на телефона",
        ["help_model_placeholder"] = "Марка и точен модел (напр. Galaxy S26 Ultra)",
        ["help_version_placeholder"] = "Версия Android / One UI / HyperOS (незадължително)",
        ["help_search_button"] = "Търси в интернет за моя телефон",
        ["help_search_required_title"] = "Нужен е моделът на телефона",
        ["help_search_required_message"] = "Първо въведи марката и точния модел на телефона.",
        ["help_close"] = "Затвори",
    };

    public static string CurrentLanguage => _language;

    public static void SetLanguage(string language)
    {
        _language = string.Equals(
            language,
            "bg",
            System.StringComparison.OrdinalIgnoreCase)
            ? "bg"
            : "en";

        Preferences.Set(LanguagePreferenceKey, _language);
    }

    public static string Get(string key)
    {
        var dictionary = _language == "bg" ? Bulgarian : English;
        return dictionary.TryGetValue(key, out string? value)
            ? value
            : key;
    }

    public static string Status(string rawStatus)
    {
        string status = rawStatus.Trim().ToUpperInvariant();

        if (_language != "bg")
            return status;

        return status switch
        {
            "IDLE" => "ГОТОВ",
            "STANDBY" => "ГОТОВ",
            "READY" => "ГОТОВ",
            "PRINTING" => "ПЕЧАТ",
            "PAUSED" => "НА ПАУЗА",
            "COMPLETE" => "ЗАВЪРШЕН",
            "CANCELLED" => "ОТКАЗАН",
            "ERROR" => "ГРЕШКА",
            "SHUTDOWN" => "АВАРИЙНО СПИРАНЕ",
            "STARTUP" => "СТАРТИРАНЕ",
            "OFFLINE" => "НЯМА ВРЪЗКА",
            "SETUP" => "НАСТРОЙКА",
            "CONNECTING" => "СВЪРЗВАНЕ",
            "UNKNOWN" => "НЕИЗВЕСТНО",
            "APP ERROR" => "ГРЕШКА В ПРИЛОЖЕНИЕТО",
            _ => status
        };
    }
}
