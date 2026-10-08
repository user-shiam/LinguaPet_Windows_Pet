using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using LinguaPet.Models;

namespace LinguaPet.Services;

public sealed class DictionaryService
{
    private static readonly Regex MarkupPattern = new("<[^>]*>", RegexOptions.Compiled);
    private static readonly Regex SingleWordPattern = new(@"^\p{L}[\p{L}\p{M}'’\-]*$", RegexOptions.Compiled);
    private readonly HttpClient _client;

    public DictionaryService(HttpClient client)
    {
        _client = client;
    }

    public static bool IsSingleWord(string value) => SingleWordPattern.IsMatch(value.Trim());

    public async Task<DictionaryEntry?> FindAsync(string word, string language, CancellationToken cancellationToken = default)
    {
        if (!IsSingleWord(word))
        {
            return null;
        }

        if (language == "en")
        {
            // Try Wiktionary first; the English fallback has occasional outages.
            DictionaryEntry? english = await GetWiktionaryDefinitionAsync(word, language, cancellationToken);
            if (english != null)
            {
                return english;
            }
            return await GetEnglishDefinitionAsync(word, cancellationToken);
        }

        return await GetWiktionaryDefinitionAsync(word, language, cancellationToken);
    }

    private async Task<DictionaryEntry?> GetEnglishDefinitionAsync(string word, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await _client.GetAsync($"https://api.dictionaryapi.dev/api/v2/entries/en/{Uri.EscapeDataString(word)}", HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(await NetworkResponse.ReadJsonAsync(response.Content, cancellationToken));
            JsonElement entry = document.RootElement[0];
            string? phonetic = entry.TryGetProperty("phonetic", out JsonElement ipa) ? ipa.GetString() : null;
            if (string.IsNullOrWhiteSpace(phonetic) && entry.TryGetProperty("phonetics", out JsonElement phonetics))
            {
                foreach (JsonElement value in phonetics.EnumerateArray())
                {
                    if (value.TryGetProperty("text", out JsonElement pronunciation) && !string.IsNullOrWhiteSpace(pronunciation.GetString()))
                    {
                        phonetic = pronunciation.GetString();
                        break;
                    }
                }
            }

            List<string> explanations = [];
            foreach (JsonElement meaning in entry.GetProperty("meanings").EnumerateArray())
            {
                string partOfSpeech = meaning.TryGetProperty("partOfSpeech", out JsonElement part) ? part.GetString() ?? "word" : "word";
                foreach (JsonElement definition in meaning.GetProperty("definitions").EnumerateArray())
                {
                    if (definition.TryGetProperty("definition", out JsonElement explanation))
                    {
                        string? value = explanation.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            explanations.Add($"{explanations.Count + 1}. ({partOfSpeech}) {value}");
                            if (explanations.Count == 3)
                            {
                                break;
                            }
                        }
                    }
                }

                if (explanations.Count == 3)
                {
                    break;
                }
            }

            if (explanations.Count > 0)
            {
                return new DictionaryEntry(string.Join("\n", explanations), phonetic, "Free Dictionary API");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException) { }
        catch (OperationCanceledException) { } // Service timeout: try the backup dictionary.
        catch (JsonException) { }
        catch (InvalidOperationException) { }

        return null;
    }

    private async Task<DictionaryEntry?> GetWiktionaryDefinitionAsync(string word, string language, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await _client.GetAsync($"https://en.wiktionary.org/api/rest_v1/page/definition/{Uri.EscapeDataString(word)}", HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(await NetworkResponse.ReadJsonAsync(response.Content, cancellationToken));
            if (!document.RootElement.TryGetProperty(language, out JsonElement entries) || entries.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            List<string> explanations = [];
            foreach (JsonElement entry in entries.EnumerateArray())
            {
                string partOfSpeech = entry.TryGetProperty("partOfSpeech", out JsonElement part) ? part.GetString() ?? "word" : "word";
                if (!entry.TryGetProperty("definitions", out JsonElement definitions))
                {
                    continue;
                }

                foreach (JsonElement definition in definitions.EnumerateArray())
                {
                    if (!definition.TryGetProperty("definition", out JsonElement explanation))
                    {
                        continue;
                    }

                    string cleaned = WebUtility.HtmlDecode(MarkupPattern.Replace(explanation.GetString() ?? "", "")).Trim();
                    if (cleaned.Length > 0)
                    {
                        explanations.Add($"{explanations.Count + 1}. ({partOfSpeech}) {cleaned}");
                        if (explanations.Count == 3)
                        {
                            break;
                        }
                    }
                }

                if (explanations.Count == 3)
                {
                    break;
                }
            }

            if (explanations.Count > 0)
            {
                return new DictionaryEntry(string.Join("\n", explanations), null, "Wiktionary (CC BY-SA) · en.wiktionary.org");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException) { }
        catch (OperationCanceledException) { }
        catch (JsonException) { }
        catch (InvalidOperationException) { }

        return null;
    }
}
