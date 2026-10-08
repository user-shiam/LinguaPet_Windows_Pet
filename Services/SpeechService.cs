using System.IO;

using System.Windows.Media;
using LinguaPet.Models;

namespace LinguaPet.Services;

public sealed class SpeechService : IDisposable
{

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
        if (text.Trim().Length > 2000)
            throw new InvalidOperationException("Use up to 2,000 characters for local pronunciation.");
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
            audioFile = Path.Combine(Path.GetTempPath(), $"LinguaPet-{Guid.NewGuid():N}.wav");
            await OfflineBackend.RunAsync(new { operation = "speak", text, language, output = audioFile, slowly }, token);
            token.ThrowIfCancellationRequested();
            ValidateAudio(await File.ReadAllBytesAsync(audioFile, token));
            var playback = new TaskCompletionSource<bool>();
            EventHandler opened = (_, _) =>
            {
                if (!_player.HasAudio)
                {
                    playback.TrySetException(new InvalidOperationException("The local pronunciation has no playable audio."));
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
                // Slower speech is synthesized by Piper; keep Windows playback at its normal rate.
                _player.SpeedRatio = 1;
                _player.Open(new Uri(audioFile));
                await playback.Task.WaitAsync(TimeSpan.FromMinutes(5), token);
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
        if (audio.Length < 44 || System.Text.Encoding.ASCII.GetString(audio, 0, 4) != "RIFF" ||
            System.Text.Encoding.ASCII.GetString(audio, 8, 4) != "WAVE")
            throw new InvalidOperationException("The local engine returned invalid audio.");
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

    }
}
