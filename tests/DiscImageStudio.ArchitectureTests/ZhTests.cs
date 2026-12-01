using System.IO;
using System.Text.RegularExpressions;
using DiscImageStudio;
using DiscImageStudio.Localization;
using DiscImageStudio.ViewModels;

/// <summary>The Chinese/English-only text (CD Extra window, album lookup, CD-Extra burn log)
/// follows the Windows display language: Chinese on a Chinese system, English otherwise.</summary>
internal static class ZhTests
{
    internal static void Run()
    {
        bool original = Zh.IsChinese;
        try
        {
            Zh.IsChinese = true;
            Require(Zh.T("中", "en") == "中" && CdExtraCdTextModel.OriginTags == "标签" && ZhExtension.Text("关闭") == "关闭",
                "a Chinese system shows Chinese");
            Zh.IsChinese = false;
            Require(Zh.T("中", "en") == "en" && CdExtraCdTextModel.OriginTags == "Tag" && ZhExtension.Text("关闭") == "Close",
                "any other system shows English");
            Require(ZhExtension.Text("没有登记的文字") == "没有登记的文字", "unknown XAML text falls back to itself");
            foreach ((string chinese, string english) in ZhExtension.English)
            {
                Require(english.Length > 0 && !Regex.IsMatch(english, "[\\u4e00-\\u9fff]"),
                    "the English counterpart contains no Chinese: " + chinese);
            }
        }
        finally
        {
            Zh.IsChinese = original;
        }
        Console.WriteLine("zh: Chinese on a Chinese system, English otherwise passed");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("zh: " + message);
    }
}
