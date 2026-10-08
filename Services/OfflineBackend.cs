using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace LinguaPet.Services;

public static class OfflineBackend
{
    public static async Task<JsonElement> RunAsync(object request, CancellationToken cancellationToken = default)
    {
        string root = AppContext.BaseDirectory;
        string python = Path.Combine(root, "OfflineRuntime", "python", "python.exe");
        string worker = Path.Combine(root, "offline", "worker.py");
        if (!File.Exists(python) || !File.Exists(worker))
            throw new InvalidOperationException("The offline language pack is missing. Install the complete LinguaPet folder.");
        var start = new ProcessStartInfo(python)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = root
        };
        start.ArgumentList.Add("-I");
        start.ArgumentList.Add("-B");
        start.ArgumentList.Add(worker);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("The offline engine could not start.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        using var registration = timeout.Token.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        });
        try
        {
            // Drain errors to avoid pipe deadlocks; never persist user text or diagnostic logs.
            Task<string> errors = ReadBoundedAsync(process.StandardError, timeout.Token);
            Task<string> output = ReadBoundedAsync(process.StandardOutput, timeout.Token);
            await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            string result = await output;
            await errors;
            using var document = JsonDocument.Parse(result);
            if (!document.RootElement.GetProperty("ok").GetBoolean())
                throw new InvalidOperationException(document.RootElement.GetProperty("error").GetString());
            return document.RootElement.GetProperty("value").Clone();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("The local engine took too long. Try a shorter sentence.");
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken token)
    {
        var text = new StringBuilder();
        char[] buffer = new char[4096];
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            if (text.Length + count > 65536) throw new InvalidOperationException("The offline engine returned too much data.");
            text.Append(buffer, 0, count);
        }
        return text.ToString();
    }
}
