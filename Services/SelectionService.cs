using System.Runtime.InteropServices;
using System.Windows;
using LinguaPet.Interop;

namespace LinguaPet.Services;

public sealed class SelectionService
{
    public async Task<string?> CaptureAsync()
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        for (int attempt = 0; attempt < 60 && NativeMethods.HotkeyModifiersHeld(); attempt++)
        {
            await Task.Delay(25);
        }

        if (NativeMethods.HotkeyModifiersHeld())
        {
            throw new InvalidOperationException("Release Ctrl and Alt after pressing the shortcut, then try again.");
        }

        await Task.Delay(60);

        IDataObject? original = null;
        try
        {
            IDataObject? clipboard = Clipboard.GetDataObject();
            if (clipboard != null)
            {
                var snapshot = new DataObject();
                foreach (string format in clipboard.GetFormats(false))
                {
                    object? data = clipboard.GetData(format, false);
                    if (data != null) snapshot.SetData(format, data, false);
                }
                original = snapshot;
            }
        }
        catch (COMException)
        {
            throw new InvalidOperationException("The clipboard is temporarily busy. Try again.");
        }

        uint before = NativeMethods.GetClipboardSequenceNumber();
        if (NativeMethods.GetForegroundWindow() != foreground)
            throw new InvalidOperationException("The active app changed. Select the text and try again.");
        if (!NativeMethods.SendCopyShortcut())
        {
            throw new InvalidOperationException("Could not copy the selection from the active application.");
        }

        string? selected = null;
        bool changed = false;
        uint capturedSequence = before;
        for (int attempt = 0; attempt < 14; attempt++)
        {
            await Task.Delay(75);
            if (NativeMethods.GetClipboardSequenceNumber() == before)
            {
                continue;
            }

            changed = true;
            try
            {
                if (Clipboard.ContainsText())
                {
                    selected = Clipboard.GetText();
                    capturedSequence = NativeMethods.GetClipboardSequenceNumber();
                    break;
                }
            }
            catch (COMException) { }
        }

        if (changed && original != null && capturedSequence != before &&
            NativeMethods.GetClipboardSequenceNumber() == capturedSequence)
        {
            try
            {
                Clipboard.SetDataObject(original, true);
            }
            catch (COMException) { }
            catch (ExternalException) { }
        }

        return string.IsNullOrWhiteSpace(selected) ? null : selected.Trim();
    }
}
