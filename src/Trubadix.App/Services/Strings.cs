using System.Globalization;
using Windows.ApplicationModel.Resources;
using Windows.Globalization;

namespace Trubadix.App.Services;

public static class Strings
{
    public const string English = "en-GB";
    public const string SwissGerman = "de-CH";

    private static ResourceLoader? loader;

    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(English);

    public static void Initialize(string? language)
    {
        var tag = language is English or SwissGerman ? language : FromSystem();
        ApplicationLanguages.PrimaryLanguageOverride = tag;
        Culture = CultureInfo.GetCultureInfo(tag);
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        loader = ResourceLoader.GetForViewIndependentUse();
    }

    public static string Get(string key)
    {
        var value = loader?.GetString(key);
        return string.IsNullOrEmpty(value) ? key : value;
    }

    public static string Format(string key, params object?[] arguments) =>
        string.Format(Culture, Get(key), arguments);

    public static string Count(string key, int count, params object?[] more)
    {
        var singular = key + "One";
        var chosen = count == 1 && Get(singular) != singular ? singular : key;
        return string.Format(Culture, Get(chosen), [count, .. more]);
    }

    private static string FromSystem() =>
        CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "de" ? SwissGerman : English;
}
