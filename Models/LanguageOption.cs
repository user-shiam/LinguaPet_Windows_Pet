namespace LinguaPet.Models;
public sealed record LanguageOption(string Name, string Code)
{
    public static IReadOnlyList<LanguageOption> All { get; } = [new("English", "en"), new("German", "de")];
}
