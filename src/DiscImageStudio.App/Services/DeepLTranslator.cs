using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace DiscImageStudio.Services;

public sealed record DeepLUsage(long Used, long Limit);

/// <summary>
/// English translation through the user's own DeepL API key (none ships with the app). A free
/// key ends in ":fx" and uses api-free.deepl.com; any other key uses api.deepl.com. Only the
/// lines the user confirmed are sent.
/// </summary>
public sealed class DeepLTranslator(string key)
{
    private readonly string _key = string.IsNullOrWhiteSpace(key)
        ? throw new DeepLException("尚未设置 DeepL API 密钥。")
        : key.Trim();

    public bool IsFreeKey => _key.EndsWith(":fx", StringComparison.Ordinal);

    public Uri Endpoint => new(IsFreeKey ? "https://api-free.deepl.com/v2/" : "https://api.deepl.com/v2/");

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0) return [];
        List<string> results = new(texts.Count);
        // DeepL takes at most 50 texts per request.
        for (int start = 0; start < texts.Count; start += 50)
        {
            string[] batch = texts.Skip(start).Take(50).ToArray();
            string body = JsonSerializer.Serialize(new { text = batch, target_lang = "EN-US" });
            using JsonDocument document = await SendAsync(HttpMethod.Post, "translate", body, cancellationToken).ConfigureAwait(false);
            string[] translated = OnlineHttp.Array(document.RootElement, "translations")
                .Select(item => OnlineHttp.Text(item, "text") ?? string.Empty).ToArray();
            if (translated.Length != batch.Length) throw new DeepLException("DeepL 返回的译文数量不对。");
            results.AddRange(translated);
        }
        return results;
    }

    public async Task<DeepLUsage> UsageAsync(CancellationToken cancellationToken = default)
    {
        using JsonDocument document = await SendAsync(HttpMethod.Get, "usage", null, cancellationToken).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        long Read(string name) => root.TryGetProperty(name, out JsonElement value) && value.TryGetInt64(out long number) ? number : 0;
        return new DeepLUsage(Read("character_count"), Read("character_limit"));
    }

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, string? json, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, new Uri(Endpoint, path));
        request.Headers.TryAddWithoutValidation("Authorization", "DeepL-Auth-Key " + _key);
        request.Headers.Accept.ParseAdd("application/json");
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        HttpReply reply;
        try
        {
            reply = await OnlineHttp.Send(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new DeepLException("无法连接 DeepL：" + exception.Message, exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DeepLException("连接 DeepL 超时。", exception);
        }

        if (reply.Status == HttpStatusCode.OK)
        {
            try { return JsonDocument.Parse(reply.Body); }
            catch (JsonException exception) { throw new DeepLException("DeepL 返回的数据无法识别。", exception); }
        }
        throw new DeepLException(Describe((int)reply.Status, IsFreeKey));
    }

    internal static string Describe(int status, bool freeKey) => status switch
    {
        401 or 403 => freeKey
            ? "DeepL 拒绝了这个密钥：请确认密钥填写正确。"
            : "DeepL 拒绝了这个密钥：请确认密钥填写正确（免费版密钥以 :fx 结尾）。",
        456 => "本月 DeepL 字符额度已用完。",
        429 => "DeepL 请求过于频繁，请稍后再试。",
        413 or 414 => "一次发送的文字太多。",
        >= 500 => "DeepL 服务暂时不可用，请稍后再试。",
        _ => $"DeepL 返回错误 {status}。",
    };
}

public sealed class DeepLException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The user's DeepL key, encrypted with Windows DPAPI for the current user
/// (CryptProtectData without machine scope) in %LOCALAPPDATA%\DiscImageStudio\deepl.key.
/// It never goes into projects, burn packages or logs.
/// </summary>
public static class DeepLKeyStore
{
    private static readonly byte[] Entropy = "DiscImageStudio.DeepL.v1"u8.ToArray();

    /// <summary>Test seam.</summary>
    public static string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiscImageStudio", "deepl.key");

    public static bool HasKey => Load() is not null;

    public static string? Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            byte[] plain = Unprotect(Convert.FromBase64String(File.ReadAllText(FilePath).Trim()));
            string key = Encoding.UTF8.GetString(plain);
            Array.Clear(plain);
            return string.IsNullOrWhiteSpace(key) ? null : key;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or FormatException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    public static void Save(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        byte[] plain = Encoding.UTF8.GetBytes(key.Trim());
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, Convert.ToBase64String(Protect(plain)));
            File.Move(temporary, FilePath, overwrite: true);
        }
        finally
        {
            Array.Clear(plain);
        }
    }

    public static void Clear()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    /// <summary>"…a1b2" for the settings box: the key itself is never shown in full by default.</summary>
    public static string Mask(string key) => key.Length <= 4 ? new string('•', key.Length) : "••••••••" + key[^4..];

    private static byte[] Protect(byte[] data) => Crypt(data, protect: true);

    private static byte[] Unprotect(byte[] data) => Crypt(data, protect: false);

    private static byte[] Crypt(byte[] data, bool protect)
    {
        DataBlob input = default, entropy = default, output = default;
        GCHandle dataHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
        GCHandle entropyHandle = GCHandle.Alloc(Entropy, GCHandleType.Pinned);
        try
        {
            input = new DataBlob(data.Length, dataHandle.AddrOfPinnedObject());
            entropy = new DataBlob(Entropy.Length, entropyHandle.AddrOfPinnedObject());
            const int UiForbidden = 0x1;
            bool ok = protect
                ? CryptProtectData(ref input, null, ref entropy, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output)
                : CryptUnprotectData(ref input, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output);
            if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            byte[] result = new byte[output.Size];
            Marshal.Copy(output.Data, result, 0, output.Size);
            return result;
        }
        finally
        {
            dataHandle.Free();
            entropyHandle.Free();
            if (output.Data != IntPtr.Zero) LocalFree(output.Data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob(int size, IntPtr data)
    {
        public int Size = size;
        public IntPtr Data = data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string? description, ref DataBlob entropy,
        IntPtr reserved, IntPtr prompt, int flags, out DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, IntPtr description, ref DataBlob entropy,
        IntPtr reserved, IntPtr prompt, int flags, out DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);
}
