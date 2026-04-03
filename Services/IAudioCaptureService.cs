namespace MusicVisualizer.Services;

/// <summary>
/// Provides real-time frequency band amplitudes from system audio output (loopback).
/// </summary>
public interface IAudioCaptureService
{
    /// <summary>Number of frequency bands (bars) to expose.</summary>
    int BandCount { get; }

    /// <summary>
    /// Latest normalised amplitude per band, values in [0..1].
    /// Updated roughly every 30 ms.
    /// </summary>
    float[] BandAmplitudes { get; }

    /// <summary>Start capturing system audio.</summary>
    void Start();

    /// <summary>Stop capturing and release resources.</summary>
    void Stop();

    bool IsRunning { get; }
}
