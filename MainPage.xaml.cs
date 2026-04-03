using MusicVisualizer.Services;
using MusicVisualizer.Views;

namespace MusicVisualizer;

public partial class MainPage : ContentPage
{
    private readonly IAudioCaptureService _audio;
    private readonly VisualizerDrawable   _drawable = new();
    private IDispatcherTimer?             _renderTimer;
    private float                         _sensitivity = 1.0f;

    public MainPage(IAudioCaptureService audio)
    {
        InitializeComponent();
        _audio = audio;

        VisualizerCanvas.Drawable = _drawable;
    }

    // ── lifecycle ──────────────────────────────────────────────────────────

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StartVisualizer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopVisualizer();
    }

    // ── start / stop ───────────────────────────────────────────────────────

    private void StartVisualizer()
    {
        _audio.Start();

        _renderTimer = Dispatcher.CreateTimer();
        _renderTimer.Interval = TimeSpan.FromMilliseconds(16); // ~60 fps
        _renderTimer.Tick    += OnRenderTick;
        _renderTimer.Start();

        UpdateUiState(running: true);
    }

    private void StopVisualizer()
    {
        _renderTimer?.Stop();
        _renderTimer = null;
        _audio.Stop();
        UpdateUiState(running: false);
    }

    // ── render tick ────────────────────────────────────────────────────────

    private void OnRenderTick(object? sender, EventArgs e)
    {
        // Apply sensitivity and hand data to the drawable
        var src = _audio.BandAmplitudes;
        if (_drawable.Amplitudes.Length != src.Length)
            _drawable.Amplitudes = new float[src.Length];

        for (int i = 0; i < src.Length; i++)
            _drawable.Amplitudes[i] = Math.Clamp(src[i] * _sensitivity, 0f, 1f);

        // Trigger redraw
        VisualizerCanvas.Invalidate();
    }

    // ── UI event handlers ──────────────────────────────────────────────────

    private void OnToggleClicked(object sender, EventArgs e)
    {
        if (_audio.IsRunning || _renderTimer is not null)
            StopVisualizer();
        else
            StartVisualizer();
    }

    private void OnSensitivityChanged(object sender, ValueChangedEventArgs e)
    {
        _sensitivity = (float)e.NewValue;
        SensitivityValueLabel.Text = $"{_sensitivity:F1}×";
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private void UpdateUiState(bool running)
    {
        ToggleButton.Text        = running ? "⏹  STOP" : "▶  START";
        ToggleButton.TextColor   = running
            ? Color.FromRgb(128, 128, 255)
            : Color.FromRgb(80, 200, 80);
        ToggleButton.BorderColor = running
            ? Color.FromRgb(48, 48, 170)
            : Color.FromRgb(30, 120, 30);

        StatusLabel.Text = running
            ? "Listening to system audio..."
            : "Paused";
    }
}
