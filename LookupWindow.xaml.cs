using System.ComponentModel;
using System.Net.Http;
using System.Windows;
using System.Windows.Input;
using LinguaPet.Models;
using LinguaPet.Services;

namespace LinguaPet;

public partial class LookupWindow : Window
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(14) };
    private readonly TranslationService _translations;
    private readonly DictionaryService _dictionary;
    private readonly SpeechService _speech = new();
    public SpeechService Speech => _speech;
    private CancellationTokenSource? _activeRequest;
    private bool _isClosing;
    private bool _initializing = true;
    private string _lastTranslation = "";

    public LookupWindow()
    {
        InitializeComponent();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("LinguaPet/1.1 (Windows language learning assistant)");
        _translations = new TranslationService(_httpClient);
        _dictionary = new DictionaryService(_httpClient);
        SourceLanguage.ItemsSource = LanguageOption.All;
        TargetLanguage.ItemsSource = LanguageOption.All;
        SourceLanguage.SelectedIndex = 1;
        TargetLanguage.SelectedIndex = 0;
        _initializing = false;
        Closing += LookupWindow_Closing;
    }

    private LanguageOption From => (LanguageOption)SourceLanguage.SelectedItem;
    private LanguageOption To => (LanguageOption)TargetLanguage.SelectedItem;

    public void PositionNear(PetWindow pet)
    {
        Rect area = SystemParameters.WorkArea;
        Height = Math.Max(MinHeight, Math.Min(760, area.Height - 16));
        double leftPreferred = pet.Left - Width - 12;
        if (leftPreferred < area.Left + 8)
        {
            leftPreferred = pet.Left + pet.Width + 12;
        }

        Left = Math.Clamp(leftPreferred, area.Left + 8, area.Right - Width - 8);
        Top = Math.Clamp(pet.Top - Height + 122, area.Top + 8, area.Bottom - Height - 8);
    }

    public void ShowStatus(string status)
    {
        StatusText.Text = status;
    }

    public Task LookupTextAsync(string text)
    {
        InputText.Text = text;
        InputText.CaretIndex = InputText.Text.Length;
        ShowStatus("Selection captured. Review it, then choose Translate + explain.");
        return Task.CompletedTask;
    }

    private async void Lookup_Click(object sender, RoutedEventArgs e) => await RunLookupAsync();

    private async Task RunLookupAsync()
    {
        if (!CanUseOnlineServices()) return;
        string text = InputText.Text.Trim();
        if (text.Length == 0)
        {
            ShowStatus("Type a word or select text in another app first.");
            return;
        }

        _activeRequest?.Cancel();
        _activeRequest?.Dispose();
        CancellationTokenSource current = new();
        _activeRequest = current;
        CancellationToken cancellationToken = current.Token;
        string source = From.Code;
        string target = To.Code;
        LookupButton.IsEnabled = false;
        _lastTranslation = "";
        TranslationSpeechButton.IsEnabled = false;
        TranslationText.Text = "Translating…";
        ResultScroll.ScrollToTop();
        MeaningText.Text = "Checking the dictionary…";
        PhoneticText.Text = "Use ▶ Original to listen.";
        ShowStatus("Looking up…");

        try
        {
            Task<string> translationTask = _translations.TranslateAsync(text, source, target, cancellationToken);
            Task<DictionaryEntry?> definitionTask = _dictionary.FindAsync(text, source, cancellationToken);
            string? translationError = null;

            try
            {
                string translated = await translationTask;
                cancellationToken.ThrowIfCancellationRequested();
                _lastTranslation = translated;
                TranslationText.Text = _lastTranslation;
                TranslationSpeechButton.IsEnabled = true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                translationError = error.Message;
                TranslationText.Text = "Translation unavailable";
            }

            try
            {
                DictionaryEntry? definition = await definitionTask;
                cancellationToken.ThrowIfCancellationRequested();
                if (definition == null)
                {
                    MeaningText.Text = DictionaryService.IsSingleWord(text)
                        ? "No dictionary definition found for this word. Try the translation or check the spelling."
                        : "This is a phrase or sentence. The translation above gives its overall meaning.";
                }
                else
                {
                    MeaningText.Text = $"{definition.Definition}\n\nSource: {definition.Provider}";
                    if (!string.IsNullOrWhiteSpace(definition.Phonetic))
                    {
                        PhoneticText.Text = definition.Phonetic;
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                MeaningText.Text = "Dictionary lookup unavailable right now.";
            }

            ShowStatus(translationError == null
                ? $"{From.Name} → {To.Name} · Ready"
                : $"Translation service: {translationError}");
        }
        finally
        {
            if (ReferenceEquals(_activeRequest, current))
            {
                LookupButton.IsEnabled = true;
            }
        }
    }

    private async void SpeakOriginal_Click(object sender, RoutedEventArgs e)
    {
        await SpeakAsync(InputText.Text, From);
    }

    private async void SpeakTranslation_Click(object sender, RoutedEventArgs e)
    {
        await SpeakAsync(_lastTranslation, To);
    }

    private async Task SpeakAsync(string text, LanguageOption language)
    {
        if (!CanUseOnlineServices()) return;
        try
        {
            ShowStatus($"Pronouncing in {language.Name} (slowly).");
            await _speech.SpeakAsync(text, language.Code, slowly: true);
            if (!_isClosing) ShowStatus($"Finished pronunciation in {language.Name}.");
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            if (!_isClosing) ShowStatus(error.Message);
        }
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastTranslation))
        {
            ShowStatus("Translate something before copying the result.");
            return;
        }

        try
        {
            Clipboard.SetText(_lastTranslation);
            ShowStatus("Translation copied to the clipboard.");
        }
        catch (Exception error)
        {
            ShowStatus(error.Message);
        }
    }

    private bool CanUseOnlineServices()
    {
        if (OnlineConsent.IsChecked == true) return true;
        ShowStatus("Read Privacy details and enable online services before sending text.");
        return false;
    }

    private void OnlineConsent_Unchecked(object sender, RoutedEventArgs e)
    {
        _activeRequest?.Cancel();
        _speech.Cancel();
        ShowStatus("Online services disabled. Requests already sent cannot be recalled.");
    }

    private void Privacy_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "LinguaPet sends the text you choose and language codes to MyMemory for translation, Wiktionary / Free Dictionary API for word meanings, and Google for pronunciation. These providers also receive your IP address and request metadata, and may keep requests under their own policies.\n\n" +
            "Online services are off until you enable them for this session. The selection shortcut only fills the input; review it before sending. Unchecking the option cancels active requests but cannot recall data already sent.\n\n" +
            "Pronunciation uses Google's online voice and needs internet access. This app does not access your microphone. Downloaded audio is saved temporarily in your Windows temp folder and deleted after playback; a crash can leave a temporary file.\n\n" +
            "LinguaPet has no analytics, accounts, or saved lookup history. Text stays in memory while the app is open.\n\n" +
            "The shortcut simulates Ctrl+C only when invoked. Clipboard restoration is best effort. Copy intentionally replaces your clipboard.\n\n" +
            "Avoid sending passwords, personal records, and confidential text to online services. Google pronunciation uses an unofficial public endpoint. This development build has not been certified for the Microsoft Store.",
            "LinguaPet privacy", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Swap_Click(object sender, RoutedEventArgs e)
    {
        _activeRequest?.Cancel();
        string previousTranslation = _lastTranslation;
        int from = SourceLanguage.SelectedIndex;
        _initializing = true;
        SourceLanguage.SelectedIndex = TargetLanguage.SelectedIndex;
        TargetLanguage.SelectedIndex = from;
        _initializing = false;

        if (!string.IsNullOrWhiteSpace(previousTranslation))
        {
            InputText.Text = previousTranslation;
        }

        _lastTranslation = "";
        TranslationSpeechButton.IsEnabled = false;
        TranslationText.Text = "Choose Translate + explain.";
        MeaningText.Text = "";
        PhoneticText.Text = "";
        ShowStatus($"Switched to {From.Name} → {To.Name}.");
    }

    private void Languages_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }

        _activeRequest?.Cancel();
        LookupButton.IsEnabled = true;
        _lastTranslation = "";
        TranslationSpeechButton.IsEnabled = false;
        TranslationText.Text = "Choose Translate + explain.";
        MeaningText.Text = "";
        PhoneticText.Text = "";
    }

    private void CaptureHelp_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private async void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            e.Handled = true;
            await RunLookupAsync();
        }
    }

    private void LookupWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _activeRequest?.Cancel();
        _activeRequest?.Dispose();
        _speech.Dispose();
        _httpClient.Dispose();
    }
}
