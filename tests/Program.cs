using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using LinguaPet;
using LinguaPet.Services;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            CheckServicesAsync().GetAwaiter().GetResult();
            CheckWindows();
            CheckSpeechValidation();
            if (args.Contains("--live-speech")) CheckLiveSpeech();
            Console.WriteLine("All checks passed.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static void CheckWindows()
    {
        var app = new App();
        app.InitializeComponent();
        var panel = new LookupWindow();
        Assert(((CheckBox)panel.FindName("OnlineConsent")).IsChecked != true, "Online services start disabled");
        panel.LookupTextAsync("private selection").GetAwaiter().GetResult();
        var status = (TextBlock)panel.FindName("StatusText");
        Assert(status.Text.Contains("Review"), "Selection capture waits for review");
        ((Task)typeof(LookupWindow).GetMethod("RunLookupAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(panel, null)!).GetAwaiter().GetResult();
        Assert(status.Text.Contains("enable online"), "Lookup requires consent");
        var pet = new PetWindow();
        Assert(pet.Width == 128 && pet.Height == 112, "Typewriter is compact");
        var keys = (Canvas)pet.FindName("KeyCanvas");
        Assert(keys.Children.Count == 19, "Typewriter has letter keys");
        var playback = typeof(PetWindow).GetMethod("PlaybackChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        playback.Invoke(pet, new object[] { true, "Guten Morgen" });
        Assert(((TextBlock)pet.FindName("SpeechBubble")).Text == "Guten", "Paper displays speech words");
        typeof(PetWindow).GetMethod("SpeechTimer_Tick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(pet, new object?[] { null, EventArgs.Empty });
        Assert(keys.Children.Cast<Border>().Any(k => k.RenderTransform is TranslateTransform t && t.Y == 2), "A key depresses during speech");
        playback.Invoke(pet, new object[] { false, "" });
        Assert(keys.Children.Cast<Border>().All(k => k.RenderTransform == Transform.Identity), "Keys reset after speech");
        panel.Close();
        pet.Close();
        app.Shutdown();
    }

    private static async Task CheckServicesAsync()
    {
        var handler = new StubHandler();
        using var client = new HttpClient(handler);
        var translation = new TranslationService(client);
        var dictionary = new DictionaryService(client);
        Assert(await translation.TranslateAsync("hello", "en", "en") == "hello" && handler.Calls == 0, "Same-language lookup stays local");
        try { await translation.TranslateAsync(new string('a', 501), "en", "de"); throw new Exception("Expected input rejection"); }
        catch (InvalidOperationException) { Assert(handler.Calls == 0, "Oversized translation is rejected before sending"); }
        handler.Response = "{\"responseStatus\":200,\"responseData\":{\"translatedText\":\" A &amp; B \"}}";
        Assert(await translation.TranslateAsync("A and B", "en", "de") == "A & B", "Translation decodes text");
        handler.Response = """
            {"responseStatus":200,"responseData":{"translatedText":""},"matches":[
              {"segment":"good morning","source":"en-GB","target":"de-DE","translation":""},
              {"segment":"good evening","source":"en-GB","target":"de-DE","translation":"Guten Abend"},
              {"segment":"good morning","source":"en-GB","target":"fr-FR","translation":"Bonjour"},
              {"segment":"good morning","source":"en-GB","target":"de-DE","translation":"guten Morgen"}]}
            """;
        Assert(await translation.TranslateAsync("good morning", "en", "de") == "guten Morgen", "Empty primary translation uses a nonempty exact match in the chosen languages");
        handler.Response = """
            {"responseStatus":200,"responseData":{"translatedText":""},"matches":[
              {"segment":"good evening","source":"en-GB","target":"de-DE","translation":"Guten Abend"}]}
            """;
        try { await translation.TranslateAsync("good morning", "en", "de"); throw new Exception("Expected unmatched translation rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Related phrases are not substituted for the requested text"); }
        handler.Response = "{\"en\":[{\"partOfSpeech\":\"adjective\",\"definitions\":[{\"definition\":\"<b>Multiple</b> variables\"}]}]}";
        Assert((await dictionary.FindAsync("multivariate", "en"))?.Definition.Contains("Multiple variables") == true, "Dictionary strips markup");
        int before = handler.Calls;
        Assert(await dictionary.FindAsync("two words", "en") == null && before == handler.Calls, "Phrases skip dictionary requests");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        try { await translation.TranslateAsync("hello", "en", "de", cancellation.Token); throw new Exception("Expected cancellation"); }
        catch (OperationCanceledException) { Console.WriteLine("PASS: Requests respect cancellation"); }
        handler.Response = new string('x', 1024 * 1024 + 1);
        try { await translation.TranslateAsync("hello", "en", "de"); throw new Exception("Expected response rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Responses have a size limit"); }
    }

    private static void CheckSpeechValidation()
    {
        SpeechService.ValidateInput("hello", "en");
        SpeechService.ValidateInput("Guten Morgen", "de");
        SpeechService.ValidateAudio(new byte[] { 73, 68, 51, 0 });
        SpeechService.ValidateAudio(new byte[] { 255, 251, 0 });
        try { SpeechService.ValidateInput(new string('x', 201), "en"); throw new Exception("Expected input rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Speech input has a length limit"); }
        try { SpeechService.ValidateInput("hello", "invalid"); throw new Exception("Expected language rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Invalid speech language rejected"); }
        try { SpeechService.ValidateAudio(System.Text.Encoding.UTF8.GetBytes("<html>error</html>")); throw new Exception("Expected audio rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Non-audio response rejected"); }
        try { SpeechService.ValidateAudio(Array.Empty<byte>()); throw new Exception("Expected empty audio rejection"); }
        catch (InvalidOperationException) { Console.WriteLine("PASS: Empty audio response rejected"); }
    }

    private static void CheckLiveSpeech()
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        string translated = Task.Run(() => new TranslationService(client).TranslateAsync("good morning", "en", "de"))
            .GetAwaiter().GetResult();
        Assert(translated.Equals("guten Morgen", StringComparison.OrdinalIgnoreCase), "Live good morning translation succeeds");
        using var speech = new SpeechService();
        bool started = false;
        speech.PlaybackChanged += (active, _) =>
        {
            if (active)
            {
                started = true;
                Assert(speech.PlaybackRate == 1, "Slow speech keeps Windows audio playback at a supported rate");
            }
        };
        Task playback = speech.SpeakAsync(translated, "de", slowly: true);
        var frame = new DispatcherFrame();
        _ = playback.ContinueWith(_ => Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() => frame.Continue = false)),
            CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.FromCurrentSynchronizationContext());
        Dispatcher.PushFrame(frame);
        playback.GetAwaiter().GetResult();
        Assert(started, "Google German audio opens and completes playback");
    }

    private static void Assert(bool passed, string message)
    {
        if (!passed) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public int Calls;
        public string Response = "{}";
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Response) });
        }
    }
}
