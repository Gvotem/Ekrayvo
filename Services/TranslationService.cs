using System.Text.Json;
using System.Net.Http;

namespace Ekrayvo.Services;

public sealed class TranslationService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<string> TranslateAsync(string text, string targetLanguage, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        var url = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl="
                  + Uri.EscapeDataString(targetLanguage)
                  + "&dt=t&q=" + Uri.EscapeDataString(text);
        using var response = await Client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        var segments = document.RootElement[0];
        return string.Concat(segments.EnumerateArray().Select(item => item[0].GetString()));
    }

    public async Task<IReadOnlyList<string>> TranslateManyAsync(
        IEnumerable<string> texts,
        string targetLanguage,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var source = texts.ToArray();
        if (source.Length == 0) return Array.Empty<string>();
        using var gate = new SemaphoreSlim(4);
        var completed = 0;
        var tasks = source.Select(async text =>
        {
            await gate.WaitAsync(cancellationToken);
            try { return await TranslateAsync(text, targetLanguage, cancellationToken); }
            catch { return text; }
            finally
            {
                gate.Release();
                progress?.Report((double)Interlocked.Increment(ref completed) / source.Length);
            }
        });
        return await Task.WhenAll(tasks);
    }
}
