# MusicVisualizer

A Windows desktop music visualizer built with .NET MAUI and NAudio. The app captures system audio output via WASAPI loopback and renders a stereo VU meter with LED-style segments, peak hold indicators, dB scale markings, and sensitivity control.

## Project Overview

This repository contains a simple yet polished audio visualization app targeting Windows using .NET MAUI.

Key features:
- Real-time stereo audio capture from the system output
- Smooth, auto-gaining VU meter rendering for left/right channels
- Peak-hold visual feedback and dB-style meter markings
- Sensitivity slider for tuning visual responsiveness
- Fallback demo mode when audio capture is unavailable

## Architecture

### UI Layer
- `MainPage.xaml` defines the UI layout, including the header, graphics surface, sensitivity slider, and start/stop button.
- `MainPage.xaml.cs` handles page lifecycle, starts and stops audio capture, drives the render timer, and forwards amplitude data to the drawable.
- `GraphicsView` is used to host the custom renderer.

### Audio Capture
- `Services/AudioCaptureService.cs` manages WASAPI loopback capture with `NAudio`.
- It reads floating-point audio samples, computes RMS levels for left and right channels, applies smoothing, and normalizes values.
- When capture fails, the service switches to a demo mode that generates a natural-looking oscillating signal.

### Visualization
- `Views/VisualizerDrawable.cs` implements `IDrawable` and renders the stereo meter.
- It draws segmented LED bars, colored zones for normal/caution/peak, peak hold markers, and annotated dB scales.
- The drawable receives `Amplitudes` from `MainPage` on every render tick and redraws at roughly 60 fps.

## How It Works

1. On startup, `MainPage` creates `AudioCaptureService` and sets the `GraphicsView.Drawable` to `VisualizerDrawable`.
2. When the page appears, the app starts audio capture and a `DispatcherTimer` that ticks every 16 ms.
3. The capture service fills `BandAmplitudes` for stereo output and applies smoothing + auto-gain.
4. Each render tick copies normalized amplitude values into the drawable and calls `VisualizerCanvas.Invalidate()`.
5. `VisualizerDrawable.Draw()` renders the current meter state to the canvas.
6. The user can toggle the visualizer and adjust sensitivity with the slider.

## Dependencies

- .NET 9.0
- Microsoft.Maui.Controls
- Microsoft.Maui.Controls.Compatibility
- NAudio 2.2.1
- NAudio.Wasapi 2.2.1

## Requirements

- Windows 10 or later
- .NET SDK 9.0
- Visual Studio 2022 / 2023 with .NET MAUI workload installed

## Build and Run

Open the solution in Visual Studio and run the `MusicVisualizer` project for the Windows target.

Or from the command line:

```powershell
cd d:\repo\MusicVisualizer
dotnet build
dotnet run -f net9.0-windows10.0.19041.0
```

## File Summary

- `MusicVisualizer.csproj` - MAUI project settings, Windows target, app metadata, and package references.
- `App.xaml` / `App.xaml.cs` - MAUI application bootstrap.
- `MainPage.xaml` / `MainPage.xaml.cs` - main UI and render loop.
- `Services/AudioCaptureService.cs` - audio capture, RMS calculation, smoothing, fallback demo mode.
- `Views/VisualizerDrawable.cs` - custom drawing logic for the stereo VU meter.

## Notes

- The app captures loopback audio, meaning it shows the sound played by the system rather than microphone input.
- If WASAPI loopback capture cannot be started, the app enters demo mode gracefully so the UI remains interactive.
- Sensitivity is exposed in the UI and multiplies the normalized amplitude before rendering.
