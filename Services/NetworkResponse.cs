using System.IO;
using System.Net.Http;
using System.Text;

namespace LinguaPet.Services;

internal static class NetworkResponse
{
    public static async Task<byte[]> ReadBytesAsync(HttpContent content, int maximumBytes, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        token = timeout.Token;
        if (content.Headers.ContentLength > maximumBytes)
            throw new InvalidOperationException("The online service returned too much data.");
        using var source = await content.ReadAsStreamAsync(token);
        using var result = new MemoryStream();
        byte[] buffer = new byte[8192];
        int count;
        while ((count = await source.ReadAsync(buffer, token)) != 0)
        {
            if (result.Length + count > maximumBytes)
                throw new InvalidOperationException("The online service returned too much data.");
            await result.WriteAsync(buffer.AsMemory(0, count), token);
        }
        return result.ToArray();
    }

    public static async Task<string> ReadJsonAsync(HttpContent content, CancellationToken token) =>
        Encoding.UTF8.GetString(await ReadBytesAsync(content, 1024 * 1024, token));
}
