using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace LinguaPet.Services;

public sealed class TranslationService
{
    private readonly HttpClient _client;

    public TranslationService(HttpClient client)
    {
        _client = client;
    }

    public async Task<string> TranslateAsync(string text, string from, string to, CancellationToken cancellationToken = default)
    {
        if (from == to)
        {
            return text;
        }

        if (Encoding.UTF8.GetByteCount(text) > 500)
        {
            throw new InvalidOperationException("The free translation service accepts at most 500 UTF-8 bytes. Select a shorter sentence.");
        }

        string url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={from}%7C{to}";
        using HttpResponseMessage response = await _client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await NetworkResponse.ReadJsonAsync(response.Content, cancellationToken));
        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("responseStatus", out JsonElement status) || status.GetInt32() != 200)
        {
            string details = root.TryGetProperty("responseDetails", out JsonElement detail)
                ? detail.ToString()
                : "Translation unavailable.";
            throw new InvalidOperationException(details);
        }

        if (!root.TryGetProperty("responseData", out JsonElement data) ||
            !data.TryGetProperty("translatedText", out JsonElement translated))
        {
            throw new InvalidOperationException("The translation service returned an unexpected response.");
        }

        string result = WebUtility.HtmlDecode(translated.GetString() ?? "").Trim();
        if (result.Length == 0)
        {
            // MyMemory sometimes chooses an empty entry despite returning a valid exact match.
            if (root.TryGetProperty("matches", out JsonElement matches) && matches.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement match in matches.EnumerateArray())
                {
                    if (!match.TryGetProperty("segment", out var segment) || segment.ValueKind != JsonValueKind.String ||
                        !string.Equals(segment.GetString()?.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase) ||
                        !match.TryGetProperty("target", out var matchTarget) || matchTarget.ValueKind != JsonValueKind.String ||
                        !MatchesLanguage(matchTarget.GetString(), to) ||
                        !match.TryGetProperty("source", out var matchSource) || matchSource.ValueKind != JsonValueKind.String ||
                        !MatchesLanguage(matchSource.GetString(), from) ||
                        !match.TryGetProperty("translation", out var alternative) || alternative.ValueKind != JsonValueKind.String)
                        continue;
                    string candidate = WebUtility.HtmlDecode(alternative.GetString() ?? "").Trim();
                    if (candidate.Length == 0 || string.Equals(candidate, text.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                    return candidate;
                }
            }
            throw new InvalidOperationException("No translation was returned.");
        }

        return result;
    }

    private static bool MatchesLanguage(string? culture, string language) =>
        string.Equals(culture, language, StringComparison.OrdinalIgnoreCase) ||
        culture?.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase) == true;
}
