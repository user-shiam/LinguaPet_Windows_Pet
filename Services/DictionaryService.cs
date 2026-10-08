using System.Text.RegularExpressions;
using LinguaPet.Models;
namespace LinguaPet.Services;
public sealed class DictionaryService
{
    public static bool IsSingleWord(string value) => Regex.IsMatch(value.Trim(), @"^\p{L}[\p{L}\p{M}'’\-]*$");
    public async Task<DictionaryEntry?> FindAsync(string word, string language, CancellationToken cancellationToken = default)
    {
        if (!IsSingleWord(word)) return null;
        var value = await OfflineBackend.RunAsync(new { operation = "meaning", text = word, language }, cancellationToken);
        if (value.ValueKind == System.Text.Json.JsonValueKind.Null) return null;
        return new DictionaryEntry(value.GetProperty("definition").GetString() ?? "", null, value.GetProperty("provider").GetString() ?? "Local dictionary");
    }
}
