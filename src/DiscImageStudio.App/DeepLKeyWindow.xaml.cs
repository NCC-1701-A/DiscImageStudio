using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using DiscImageStudio.Services;

namespace DiscImageStudio;

/// <summary>Enter, test, save or remove the user's own DeepL API key. Testing asks DeepL for
/// this month's usage, which costs no characters.</summary>
public sealed partial class DeepLKeyWindow : TransitionWindow
{
    private CancellationTokenSource? _test;

    public DeepLKeyWindow()
    {
        InitializeComponent();
        ShowCurrent();
        KeyBox.PasswordChanged += (_, _) => StatusText.Text = string.Empty;
        TestButton.Click += async (_, _) => await TestAsync();
        SaveButton.Click += (_, _) => Save();
        RemoveButton.Click += async (_, _) => await RemoveAsync();
        PreviewKeyDown += (_, e) => { if (KeyConfirm.HandleKeyDown(e.Key, Keyboard.Modifiers)) e.Handled = true; };
        Closed += (_, _) =>
        {
            _test?.Cancel();
            KeyConfirm.CancelPending();
        };
        Loaded += (_, _) => KeyBox.Focus();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowCorners.Apply(this);
        WindowCorners.EnableTransitions(new WindowInteropHelper(this).Handle);
    }

    private void ShowCurrent()
    {
        string? key = DeepLKeyStore.Load();
        CurrentKey.Text = key is null ? "尚未保存密钥。"
            : $"已保存：{DeepLKeyStore.Mask(key)}（{(key.EndsWith(":fx", StringComparison.Ordinal) ? "免费版" : "专业版")}）。输入新密钥可替换。";
        RemoveButton.IsEnabled = key is not null;
    }

    /// <summary>The typed key, else the saved one.</summary>
    private string? KeyToUse => string.IsNullOrWhiteSpace(KeyBox.Password) ? DeepLKeyStore.Load() : KeyBox.Password.Trim();

    private async Task TestAsync()
    {
        string? key = KeyToUse;
        if (key is null) { StatusText.Text = "请先输入密钥。"; return; }
        _test?.Cancel();
        using CancellationTokenSource test = new();
        _test = test;
        TestButton.IsEnabled = false;
        StatusText.Text = "正在连接 DeepL…";
        try
        {
            DeepLUsage usage = await new DeepLTranslator(key).UsageAsync(test.Token);
            StatusText.Text = DescribeUsage(usage);
        }
        catch (DeepLException exception) { StatusText.Text = exception.Message; }
        catch (OperationCanceledException) { }
        finally
        {
            if (_test == test) _test = null;
            TestButton.IsEnabled = true;
        }
    }

    internal static string DescribeUsage(DeepLUsage usage)
        => usage.Limit > 0
            ? $"密钥可用。本月已用 {usage.Used:N0} / {usage.Limit:N0} 字符，剩余 {Math.Max(0, usage.Limit - usage.Used):N0}。"
            : $"密钥可用。本月已用 {usage.Used:N0} 字符。";

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(KeyBox.Password))
        {
            if (DeepLKeyStore.HasKey) { DialogResult = true; return; }
            StatusText.Text = "请先输入密钥。";
            return;
        }
        try
        {
            DeepLKeyStore.Save(KeyBox.Password);
            DialogResult = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            StatusText.Text = "无法保存密钥：" + exception.Message;
        }
    }

    private async Task RemoveAsync()
    {
        if (!await KeyConfirm.ShowAsync("删除密钥", "删除本机保存的 DeepL 密钥？之后翻译需要重新输入。", "删除")) return;
        try
        {
            DeepLKeyStore.Clear();
            KeyBox.Clear();
            ShowCurrent();
            StatusText.Text = "已删除。";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = "无法删除：" + exception.Message;
        }
    }
}
