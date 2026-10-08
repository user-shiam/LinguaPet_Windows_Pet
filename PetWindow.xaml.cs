using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LinguaPet.Interop;
using LinguaPet.Services;

namespace LinguaPet;

public partial class PetWindow : Window
{
    private const int LookupHotkeyId = 1791;
    private readonly SelectionService _selection = new();
    private readonly DispatcherTimer _speechTimer;
    private readonly List<Border> _keys = [];
    private string[] _spokenWords = [];
    private int _keyFrame;
    private bool _speaking;
    private LookupWindow? _lookup;
    private HwndSource? _windowSource;
    private bool _hotkeyRegistered;
    private bool _captureBusy;
    private double _originalLeft;
    private double _originalTop;

    public PetWindow()
    {
        InitializeComponent();
        BuildKeys();
        _speechTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        _speechTimer.Tick += SpeechTimer_Tick;
        Loaded += PetWindow_Loaded;
        SourceInitialized += PetWindow_SourceInitialized;
        Closing += PetWindow_Closing;
    }

    private void PetWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Rect area = SystemParameters.WorkArea;
        Left = area.Right - Width - 24;
        Top = area.Bottom - Height - 18;
    }

    private void PetWindow_SourceInitialized(object? sender, EventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(handle);
        _windowSource?.AddHook(WindowHook);
        _hotkeyRegistered = NativeMethods.RegisterHotKey(handle, LookupHotkeyId,
            NativeMethods.ModControl | NativeMethods.ModAlt | NativeMethods.ModNoRepeat, (uint)KeyInterop.VirtualKeyFromKey(Key.L));
    }

    private IntPtr WindowHook(IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.WmHotKey && wParam.ToInt32() == LookupHotkeyId)
        {
            handled = true;
            _ = CaptureSelectionAsync();
        }

        return IntPtr.Zero;
    }

    private void Pet_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _originalLeft = Left;
        _originalTop = Top;
        try
        {
            DragMove();
        }
        catch (InvalidOperationException) { }

        if (Math.Abs(Left - _originalLeft) <= 3 && Math.Abs(Top - _originalTop) <= 3)
        {
            TogglePanel();
        }
        else if (_lookup?.IsVisible == true)
        {
            _lookup.PositionNear(this);
        }
    }

    private void TogglePanel()
    {
        if (_lookup?.IsVisible == true)
        {
            _lookup.Hide();
            return;
        }

        OpenPanel();
    }

    private LookupWindow OpenPanel()
    {
        if (_lookup == null)
        {
            _lookup = new LookupWindow();
            _lookup.Speech.PlaybackChanged += PlaybackChanged;
        }
        _lookup.PositionNear(this);
        if (!_lookup.IsVisible)
        {
            _lookup.Show();
        }

        _lookup.Activate();
        if (!_hotkeyRegistered)
        {
            _lookup.ShowStatus("Ctrl+Alt+L is already used by another application. You can type and translate here.");
        }

        return _lookup;
    }

    private async Task CaptureSelectionAsync()
    {
        if (_captureBusy)
        {
            return;
        }

        _captureBusy = true;
        try
        {
            string? selected = await _selection.CaptureAsync();
            if (selected == null)
            {
                OpenPanel().ShowStatus("No selectable text was copied. Highlight text in another app, then press Ctrl+Alt+L.");
                return;
            }

            LookupWindow panel = OpenPanel();
            await panel.LookupTextAsync(selected);
        }
        catch (Exception error)
        {
            OpenPanel().ShowStatus(error.Message);
        }
        finally
        {
            _captureBusy = false;
        }
    }

    private void BuildKeys()
    {
        string[] rows = ["QWERTYUIOP", "ASDFGHJKL"];
        for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column < rows[row].Length; column++)
            {
                var key = new Border
                {
                    Width = 11, Height = 11, CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(Color.FromRgb(233, 222, 194)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(29, 62, 53)), BorderThickness = new Thickness(1),
                    Child = new TextBlock { Text = rows[row][column].ToString(), FontFamily = new FontFamily("Consolas"),
                        FontSize = 6, Foreground = Brushes.DarkSlateGray, HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center }
                };
                Canvas.SetLeft(key, column * 12 + row * 6);
                Canvas.SetTop(key, row * 15);
                KeyCanvas.Children.Add(key);
                _keys.Add(key);
            }
    }

    private void OpenMenu_Click(object sender, RoutedEventArgs e) => OpenPanel();

    private void PlaybackChanged(bool speaking, string text)
    {
        _speaking = speaking;
        _spokenWords = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (speaking) SpeechBubble.Text = _spokenWords.FirstOrDefault() ?? "Aa!";
        SpeechBubble.ToolTip = speaking ? text : "Click to translate and pronounce";
        UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        ActivityLabel.Text = _speaking ? "speaking" : "ready";
        ActivityLight.Fill = _speaking ? Brushes.Goldenrod : new SolidColorBrush(Color.FromRgb(156, 182, 168));
        if (_speaking) _speechTimer.Start();
        else
        {
            _speechTimer.Stop();
            foreach (var key in _keys) key.RenderTransform = Transform.Identity;
            Carriage.RenderTransform = Transform.Identity;
            SpeechBubble.Text = "Aa!";
        }
    }

    private void SpeechTimer_Tick(object? sender, EventArgs e)
    {
        foreach (var key in _keys) key.RenderTransform = Transform.Identity;
        _keys[(_keyFrame++ * 7) % _keys.Count].RenderTransform = new TranslateTransform(0, 2);
        Carriage.RenderTransform = new TranslateTransform(_keyFrame % 8 - 4, 0);
        if (!_speaking || _lookup == null || _spokenWords.Length == 0) return;
        double duration = _lookup.Speech.Duration.TotalSeconds;
        // Estimate word timing from local audio progress.
        int index = duration > 0
            ? Math.Clamp((int)(_lookup.Speech.Position.TotalSeconds / duration * _spokenWords.Length), 0, _spokenWords.Length - 1)
            : 0;
        SpeechBubble.Text = _spokenWords[index];
    }

    private void ExitMenu_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void PetWindow_Closing(object? sender, CancelEventArgs e)
    {
        _speechTimer.Stop();
        if (_hotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(new WindowInteropHelper(this).Handle, LookupHotkeyId);
        }

        _windowSource?.RemoveHook(WindowHook);
        if (_lookup != null)
        {
            _lookup.Speech.PlaybackChanged -= PlaybackChanged;
            _lookup.Close();
        }
    }
}
