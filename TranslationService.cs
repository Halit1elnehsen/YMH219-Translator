using System.Net;
using System.Text.Json;

namespace YMH219_Translator;

public sealed record LanguageOption(string Name, string Code)
{
    public override string ToString() => Name;
}

public sealed record TranslationResult(string Text, string SourceLanguage, string TargetLanguage);

public sealed class TranslationService : IDisposable
{
    private readonly HttpClient _client;
    private readonly bool _ownsClient;
    private static readonly Uri Endpoint = new("https://api.mymemory.translated.net/get");

    public TranslationService(HttpClient? client = null)
    {
        _client = client ?? new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        _ownsClient = client is null;
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
    }

    public async Task<TranslationResult> TranslateAsync(string text, LanguageOption source, LanguageOption target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Çevrilecek metin boş olamaz.", nameof(text));
        if (source.Code == target.Code) throw new ArgumentException("Kaynak ve hedef diller farklı olmalı.");

        var query = $"q={Uri.EscapeDataString(text)}&langpair={Uri.EscapeDataString($"{source.Code}|{target.Code}")}&mt=1";
        using var response = await _client.GetAsync(new Uri($"{Endpoint}?{query}"), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new TranslationServiceException($"Çeviri servisi HTTP {(int)response.StatusCode} yanıtı verdi.");

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var status = root.TryGetProperty("responseStatus", out var statusElement) && statusElement.TryGetInt32(out var parsedStatus)
            ? parsedStatus : 0;
        var details = root.TryGetProperty("responseDetails", out var detailElement) ? detailElement.GetString() : null;
        if (status is < 200 or >= 300)
            throw new TranslationServiceException(string.IsNullOrWhiteSpace(details) ? "Çeviri servisi isteği tamamlayamadı." : details);

        if (!root.TryGetProperty("responseData", out var data) || !data.TryGetProperty("translatedText", out var translated))
            throw new TranslationServiceException("Servisten beklenen çeviri alanı gelmedi.");

        var output = WebUtility.HtmlDecode(translated.GetString() ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(output))
            throw new TranslationServiceException("Servis boş bir çeviri döndürdü. Metni değiştirip yeniden deneyin.");

        return new TranslationResult(output, source.Name, target.Name);
    }

    public void Dispose()
    {
        if (_ownsClient) _client.Dispose();
    }
}

public sealed class TranslationServiceException(string message) : Exception(message);
