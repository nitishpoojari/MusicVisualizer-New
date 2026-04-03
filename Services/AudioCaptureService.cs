using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.InteropServices;

namespace MusicVisualizer.Services;

/// <summary>
/// Captures the Windows system audio output (WASAPI loopback) and
/// exposes per-channel (L/R) normalised RMS amplitudes.
/// BandAmplitudes[0] = Left, BandAmplitudes[1] = Right.
/// </summary>
public sealed class AudioCaptureService : IAudioCaptureService, IDisposable
{
    // ── configuration ──────────────────────────────────────────────────────
    private const int   BandCountValue = 2;       // stereo: 0=L, 1=R
    private const float SmoothingUp    = 0.60f;   // attack  (how fast meters rise)
    private const float SmoothingDown  = 0.15f;   // release (how fast meters fall)
    private const float NoiseFloor     = 0.0005f; // ignore below this RMS

    // ── state ─────────────────────────────────────────────────────────────
    private WasapiLoopbackCapture? _capture;
    private readonly float[] _bandAmplitudes = new float[BandCountValue];
    private readonly float[] _peakAmplitudes = new float[BandCountValue]; // for auto-gain

    public int     BandCount      => BandCountValue;
    public float[] BandAmplitudes => _bandAmplitudes;
    public bool    IsRunning      => _capture?.CaptureState == CaptureState.Capturing;

    // ── public API ────────────────────────────────────────────────────────

    public void Start()
    {
        if (IsRunning) return;
        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable    += OnDataAvailable;
            _capture.RecordingStopped += (_, _) => { };
            _capture.StartRecording();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AudioCapture] Failed to start: {ex.Message}");
            StartDemoMode();
        }
    }

    public void Stop()
    {
        _demoTimer?.Stop();
        _demoTimer = null;
        if (_capture is null) return;
        _capture.StopRecording();
        _capture.DataAvailable -= OnDataAvailable;
        _capture.Dispose();
        _capture = null;
    }

    public void Dispose() => Stop();

    // ── audio data handler ───────────────────────────────────────────────

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        int floatCount = e.BytesRecorded / sizeof(float);
        var samples    = MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
        int channels   = _capture!.WaveFormat.Channels;

        double sumL = 0, sumR = 0;
        int frames = 0;

        for (int i = 0; i + channels <= floatCount; i += channels)
        {
            float l = samples[i];
            float r = channels > 1 ? samples[i + 1] : l;
            sumL += l * l;
            sumR += r * r;
            frames++;
        }

        if (frames == 0) return;

        UpdateChannel(0, (float)Math.Sqrt(sumL / frames));
        UpdateChannel(1, (float)Math.Sqrt(sumR / frames));
    }

    private void UpdateChannel(int ch, float rms)
    {
        // Auto-gain: track running peak so the meter fills the display nicely
        if (rms > _peakAmplitudes[ch])
            _peakAmplitudes[ch] = rms;
        else
            _peakAmplitudes[ch] = Math.Max(NoiseFloor, _peakAmplitudes[ch] * 0.9995f);

        float norm = _peakAmplitudes[ch] > NoiseFloor
            ? Math.Clamp(rms / _peakAmplitudes[ch], 0f, 1f)
            : 0f;

        float prev = _bandAmplitudes[ch];
        _bandAmplitudes[ch] = norm > prev
            ? prev + (norm - prev) * SmoothingUp
            : prev + (norm - prev) * (1f - SmoothingDown);
    }

    // ── demo / fallback mode ─────────────────────────────────────────────

    private IDispatcherTimer? _demoTimer;
    private double _demoPhase;
    private readonly Random _rng = new();

    private void StartDemoMode()
    {
        _demoTimer = Application.Current!.Dispatcher.CreateTimer();
        _demoTimer.Interval = TimeSpan.FromMilliseconds(33);
        _demoTimer.Tick += (_, _) => TickDemo();
        _demoTimer.Start();
    }

    private void TickDemo()
    {
        _demoPhase += 0.05;
        for (int ch = 0; ch < BandCountValue; ch++)
        {
            double t      = _demoPhase + ch * 1.1;
            float  target = (float)(
                0.55 + 0.35 * Math.Sin(t * 1.2)
                     + 0.10 * Math.Sin(t * 3.1)
                     + 0.04 * (_rng.NextDouble() - 0.5));
            target = Math.Clamp(target, 0f, 1f);
            float prev = _bandAmplitudes[ch];
            _bandAmplitudes[ch] = target > prev
                ? prev + (target - prev) * SmoothingUp
                : prev + (target - prev) * (1f - SmoothingDown);
        }
    }
}
