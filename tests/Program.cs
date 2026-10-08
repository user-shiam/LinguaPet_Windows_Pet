using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using LinguaPet;
using LinguaPet.Models;
using LinguaPet.Services;

internal static class Program
{
    static int passed;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS " + message);
        passed++;
    }
    static void Reject(Action action, string message)
    {
        try { action(); } catch (InvalidOperationException) { Check(true, message); return; }
        throw new Exception(message);
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Check(LanguageOption.All.Select(x => x.Code).SequenceEqual(new[] { "en", "de" }), "Only installed offline languages are offered");
            SpeechService.ValidateInput(new string('a', 201), "en");
            Check(true, "The old 200-character provider limit is removed");
            Reject(() => SpeechService.ValidateInput(new string('a', 2001), "en"), "Local input size is bounded");
            Reject(() => SpeechService.ValidateInput("hello", "fr"), "Missing languages are rejected");
            Reject(() => SpeechService.ValidateAudio("<html>error</html>"u8.ToArray()), "Invalid audio is rejected");
            Check(DictionaryService.IsSingleWord("Straße") && !DictionaryService.IsSingleWord("good morning"), "Word lookup accepts Unicode and excludes sentences");
            var app = new App();
            app.InitializeComponent();
            var window = new LookupWindow();
            Check(!((System.Windows.Controls.Button)window.FindName("TranslationSpeechButton")).IsEnabled, "Empty translations cannot be spoken");
            window.Close();
            var translation = new TranslationService();
            string german = Task.Run(() => translation.TranslateAsync("Good morning.", "en", "de")).GetAwaiter().GetResult();
            Console.WriteLine("German: " + german);
            Check(german.Contains("Morgen", StringComparison.OrdinalIgnoreCase), "Real English to German model runs locally");
            string english = Task.Run(() => translation.TranslateAsync("Guten Morgen.", "de", "en")).GetAwaiter().GetResult();
            Console.WriteLine("English: " + english);
            Check(english.Contains("morning", StringComparison.OrdinalIgnoreCase), "Real German to English model runs locally");
            string longText = string.Join(" ", Enumerable.Repeat("Good morning. I like learning German.", 18));
            string longResult = Task.Run(() => translation.TranslateAsync(longText, "en", "de")).GetAwaiter().GetResult();
            Check(longResult.Length > 500, "Long offline translation exceeds the former provider limit");
            var pet = new PetWindow();
            Check(pet.Width <= 128 && pet.Height <= 112, "The animated typewriter stays compact");
            pet.Close();
            var dictionary = new DictionaryService();
            var meaning = Task.Run(() => dictionary.FindAsync("dog", "en")).GetAwaiter().GetResult();
            Check(meaning?.Definition.Length > 10 && meaning.Provider.Contains("WordNet"), "Local English definitions work");
            var related = Task.Run(() => dictionary.FindAsync("Haus", "de")).GetAwaiter().GetResult();
            Check(related?.Definition.Contains("synonyms") == true && related.Provider.Contains("OpenThesaurus"), "Local German synonyms are honestly labelled");
            using (var cancel = new CancellationTokenSource())
            {
                cancel.Cancel();
                try { Task.Run(() => translation.TranslateAsync("hello", "en", "de", cancel.Token)).GetAwaiter().GetResult(); throw new Exception("Cancellation failed"); }
                catch (OperationCanceledException) { Check(true, "Cancelled inference terminates"); }
            }
            foreach (string language in new[] { "en", "de" })
            {
                string wav = Path.Combine(Path.GetTempPath(), "LinguaPet-test-" + Guid.NewGuid().ToString("N") + ".wav");
                try
                {
                    Task.Run(() => OfflineBackend.RunAsync(new { operation = "speak", language, text = language == "en" ? "Good morning." : "Guten Morgen.", output = wav, slowly = true })).GetAwaiter().GetResult();
                    byte[] data = File.ReadAllBytes(wav);
                    SpeechService.ValidateAudio(data);
                    Check(data.Length > 10000 && data.Skip(44).Any(x => x > 10), "Real " + language + " voice produces nonempty WAV audio locally");
                }
                finally { File.Delete(wav); }
            }
            if (args.Contains("--playback"))
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                using var speech = new SpeechService();
                bool started = false;
                speech.PlaybackChanged += (playing, _) => { if (playing) started = speech.PlaybackRate == 1; };
                var frame = new DispatcherFrame();
                Task task = speech.SpeakAsync("Guten Morgen.", "de", true);
                task.ContinueWith(_ => Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false), TaskScheduler.FromCurrentSynchronizationContext());
                Dispatcher.PushFrame(frame);
                task.GetAwaiter().GetResult();
                Check(started, "Windows completes local audio playback at audible normal rate");
            }
            Console.WriteLine($"{passed} checks passed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
