using System.Text.Json;
namespace LinguaPet.Services;
public sealed class TranslationService
{
    public async Task<string> TranslateAsync(string text, string from, string to, CancellationToken cancellationToken = default)
    {
        SpeechService.ValidateInput(text, from);
        SpeechService.ValidateInput(text, to);
        if (from == to) return text;
        var value = await OfflineBackend.RunAsync(new { operation = "translate", text, language = from, target = to }, cancellationToken);
        return value.GetString() ?? throw new InvalidOperationException("The local model returned no translation.");
    }
}
