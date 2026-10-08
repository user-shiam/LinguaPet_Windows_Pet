namespace LinguaPet.Models;

public sealed record LanguageOption(string Name, string Code)
{
    public static IReadOnlyList<LanguageOption> All { get; } =
    [
        new("English", "en"),
        new("German", "de"),
        new("French", "fr"),
        new("Spanish", "es"),
        new("Italian", "it"),
        new("Portuguese", "pt"),
        new("Dutch", "nl"),
        new("Bengali", "bn"),
        new("Hindi", "hi"),
        new("Arabic", "ar")
    ];
}
