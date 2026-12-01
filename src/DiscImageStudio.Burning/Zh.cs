using System.Globalization;
using System.Runtime.InteropServices;

namespace DiscImageStudio;

/// <summary>Text that exists in Chinese and English only (the CD Extra window, its album lookup
/// and the CD-Extra burn log). It follows the Windows display language, not the language chosen
/// in the application: Chinese when the user's preferred display language is Simplified or
/// Traditional Chinese, English otherwise.</summary>
public static class Zh
{
    /// <summary>Overrides the detection: a value starting with "zh" selects Chinese, anything
    /// else English. For tests and screenshots.</summary>
    public const string OverrideVariable = "DISCIMAGESTUDIO_SYSTEM_LANGUAGE";

    private static bool? _chinese;

    public static bool IsChinese
    {
        get => _chinese ??= Detect();
        set => _chinese = value;
    }

    /// <summary>Both arguments are evaluated, so interpolation holes must not have side effects.</summary>
    public static string T(string chinese, string english) => IsChinese ? chinese : english;

    private static bool Detect()
    {
        string? forced = Environment.GetEnvironmentVariable(OverrideVariable);
        if (!string.IsNullOrWhiteSpace(forced))
            return forced.Trim().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        if (OperatingSystem.IsWindows())
        {
            // The primary language of the user's preferred display language; 0x04 is Chinese
            // (Simplified and Traditional alike). The application may already have replaced
            // CultureInfo.CurrentUICulture with its own language, so that is not consulted.
            try { return (GetUserDefaultUILanguage() & 0x3FF) == 0x04; }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException) { }
        }
        return CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "zh";
    }

    [DllImport("kernel32.dll")]
    private static extern ushort GetUserDefaultUILanguage();
}
