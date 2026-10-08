using System.IO;
using System.Net.Http;
using System.Windows.Media;
using LinguaPet.Models;

namespace LinguaPet.Services;

public sealed class SpeechService : IDisposable
{
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly MediaPlayer _player = new();
    private CancellationTokenSource? _request;
    public event Action<bool, string>? PlaybackChanged;
    public TimeSpan Position => _player.Position;
    public TimeSpan Duration => _player.NaturalDuration.HasTimeSpan ? _player.NaturalDuration.TimeSpan : TimeSpan.Zero;
    public double PlaybackRate => _player.SpeedRatio;
    public void Cancel() => Stop();

    public static void ValidateInput(string text, string language)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("There is no text to pronounce. Translate first to hear the translation.");
        if (text.Trim().Length > 200)
            throw new InvalidOperationException("Google pronunciation accepts up to 200 characters. Please use a shorter sentence.");
        if (!LanguageOption.All.Any(option => option.Code == language))
            throw new InvalidOperationException("Choose a supported pronunciation language.");
    }

    public async Task SpeakAsync(string text, string language, bool slowly = false)
    {
        text = text.Trim();
        ValidateInput(text, language);
        Stop();
        using var request = new CancellationTokenSource();
        _request = request;
        var token = request.Token;
        string? audioFile = null;
        try
        {
            string speed = slowly ? "0.24" : "1";
            string url = $"https://translate.google.com/translate_tts?ie=UTF-8&client=tw-ob&ttsspeed={speed}&tl={Uri.EscapeDataString(language)}&q={Uri.EscapeDataString(text)}";
            byte[] audio;
            try
            {
                using var response = await _client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentType?.MediaType != "audio/mpeg")
                    throw new InvalidOperationException("The speech service returned an unexpected audio format.");
                audio = await NetworkResponse.ReadBytesAsync(response.Content, 2 * 1024 * 1024, token);
                ValidateAudio(audio);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                throw new InvalidOperationException("Google pronunciation is unavailable. Check your internet connection and try again.", error);
            }
            token.ThrowIfCancellationRequested();
            audioFile = Path.Combine(Path.GetTempPath(), $"LinguaPet-{Guid.NewGuid():N}.mp3");
            await File.WriteAllBytesAsync(audioFile, audio, token);
            token.ThrowIfCancellationRequested();
            var playback = new TaskCompletionSource<bool>();
            EventHandler opened = (_, _) =>
            {
                if (!_player.HasAudio)
                {
                    playback.TrySetException(new InvalidOperationException("The downloaded pronunciation has no playable audio."));
                    return;
                }
                _player.Play();
                PlaybackChanged?.Invoke(true, text);
            };
            EventHandler ended = (_, _) => playback.TrySetResult(true);
            EventHandler<ExceptionEventArgs> failed = (_, e) => playback.TrySetException(
                new InvalidOperationException("Audio playback failed. Check your Windows sound output.", e.ErrorException));
            _player.MediaOpened += opened;
            _player.MediaEnded += ended;
            _player.MediaFailed += failed;
            try
            {
                _player.Volume = 1;
                _player.IsMuted = false;
                // WPF may suppress audio at other playback rates. Request slower speech from Google instead.
                _player.SpeedRatio = 1;
                _player.Open(new Uri(audioFile));
                await playback.Task.WaitAsync(TimeSpan.FromMinutes(2), token);
            }
            finally
            {
                _player.MediaOpened -= opened;
                _player.MediaEnded -= ended;
                _player.MediaFailed -= failed;
            }
        }
        finally
        {
            if (ReferenceEquals(_request, request)) Stop();
            if (audioFile != null)
                try { File.Delete(audioFile); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public static void ValidateAudio(byte[] audio)
    {
        bool id3 = audio.Length >= 3 && audio[0] == 'I' && audio[1] == 'D' && audio[2] == '3';
        bool frame = audio.Length >= 3 && audio[0] == 0xff && (audio[1] & 0xe0) == 0xe0;
        if (!id3 && !frame) throw new InvalidOperationException("The speech service returned invalid audio.");
    }

    private void Stop()
    {
        _request?.Cancel();
        _request = null;
        _player.Close();
        PlaybackChanged?.Invoke(false, "");
    }

    public void Dispose()
    {
        Stop();
        _client.Dispose();
    }
}
