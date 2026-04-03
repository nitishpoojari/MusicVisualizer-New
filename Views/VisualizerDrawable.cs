namespace MusicVisualizer.Views;

/// <summary>
/// Renders a hi-fi stereo VU meter with two segmented LED bars (L / R),
/// peak-hold indicators, dB scale, and a glow effect.
/// </summary>
public sealed class VisualizerDrawable : IDrawable
{
    // ── meter layout ─────────────────────────────────────────────────────
    private const int   TotalSegments = 52;    // LED segments per bar
    private const float SegGap        = 2.0f;  // px gap between segments
    private const float BarGap        = 14f;   // px gap between L and R bars

    // ── colour zone boundaries (fraction of total segments, bottom→top) ──
    private const float GreenEnd  = 0.69f;  // 0 – 69 %  → green
    private const float YellowEnd = 0.85f;  // 69 – 85 % → yellow
                                            // 85 – 100 % → red

    // ── peak hold ────────────────────────────────────────────────────────
    private const int   PeakHoldFrames = 58; // ~1 s at 60 fps
    private const float PeakDecay      = 0.011f;

    private readonly float[] _peakHold  = [0f, 0f];
    private readonly int[]   _peakTimer = [0, 0];

    // ── data set by the page ─────────────────────────────────────────────
    public float[] Amplitudes { get; set; } = [0f, 0f];

    // ── IDrawable ─────────────────────────────────────────────────────────

    public void Draw(ICanvas canvas, RectF rect)
    {
        canvas.Antialias = true;
        DrawBackground(canvas, rect);

        if (Amplitudes.Length < 2) return;

        UpdatePeakHold();

        // ── layout ───────────────────────────────────────────────────────
        const float scaleW  = 30f;   // width of dB scale column
        const float sidePad = 8f;
        const float topPad  = 28f;   // room for dB readout at top
        const float botPad  = 26f;   // room for L/R labels at bottom

        float avail   = rect.Width - sidePad * 2 - scaleW * 2;
        float barW    = (avail - BarGap) / 2f;
        float meterH  = rect.Height - topPad - botPad;
        float meterY  = rect.Top + topPad;
        float lX      = rect.Left  + sidePad + scaleW;
        float rX      = lX + barW + BarGap;

        // ── draw components ───────────────────────────────────────────────
        DrawScale(canvas, rect.Left + sidePad, meterY, scaleW, meterH, alignRight: true);
        DrawScale(canvas, rX + barW,           meterY, scaleW, meterH, alignRight: false);

        DrawMeter(canvas, lX, meterY, barW, meterH, Amplitudes[0], _peakHold[0]);
        DrawMeter(canvas, rX, meterY, barW, meterH, Amplitudes[1], _peakHold[1]);

        DrawChannelLabel(canvas, "L", lX + barW / 2f, rect.Bottom - 10f);
        DrawChannelLabel(canvas, "R", rX + barW / 2f, rect.Bottom - 10f);

        DrawDbReadout(canvas, Amplitudes[0], lX + barW / 2f, meterY - 14f);
        DrawDbReadout(canvas, Amplitudes[1], rX + barW / 2f, meterY - 14f);
    }

    // ── peak hold bookkeeping ─────────────────────────────────────────────

    private void UpdatePeakHold()
    {
        for (int ch = 0; ch < 2; ch++)
        {
            float amp = Amplitudes[ch];
            if (amp >= _peakHold[ch])
            {
                _peakHold[ch]  = amp;
                _peakTimer[ch] = PeakHoldFrames;
            }
            else if (_peakTimer[ch] > 0)
            {
                _peakTimer[ch]--;
            }
            else
            {
                _peakHold[ch] = Math.Max(0f, _peakHold[ch] - PeakDecay);
            }
        }
    }

    // ── segmented LED bar ─────────────────────────────────────────────────

    private static void DrawMeter(ICanvas canvas,
        float x, float y, float w, float h, float amp, float peak)
    {
        float segH = (h - SegGap * (TotalSegments - 1)) / TotalSegments;

        int litCount = (int)Math.Round(amp  * TotalSegments);
        int peakSeg  = Math.Min((int)Math.Round(peak * TotalSegments), TotalSegments - 1);

        for (int s = 0; s < TotalSegments; s++)
        {
            // s = 0 → bottom, s = TotalSegments-1 → top
            float sFrac = (float)s / TotalSegments;
            float sy    = y + h - (s + 1) * segH - s * SegGap;

            bool lit    = s < litCount;
            bool isPeak = s == peakSeg && peak > 0.02f;

            if (isPeak)
            {
                DrawSegmentGlow(canvas, x, sy, w, segH, Color.FromRgb(0, 215, 255), 0.45f, 4f);
                canvas.Alpha     = 1f;
                canvas.FillColor = Color.FromRgb(0, 215, 255);
                canvas.FillRoundedRectangle(x, sy, w, segH, 1.5f);
                // bright centre stripe
                canvas.Alpha     = 0.55f;
                canvas.FillColor = Colors.White;
                canvas.FillRoundedRectangle(x + 2, sy + segH * 0.2f, w - 4, segH * 0.35f, 1f);
            }
            else if (lit)
            {
                Color onColor = sFrac < GreenEnd  ? Color.FromRgb(0,   228,  40)
                              : sFrac < YellowEnd ? Color.FromRgb(255, 210,   0)
                                                  : Color.FromRgb(255,  35,  20);
                DrawSegmentGlow(canvas, x, sy, w, segH, onColor, 0.22f, 3f);
                canvas.Alpha     = 1f;
                canvas.FillColor = onColor;
                canvas.FillRoundedRectangle(x, sy, w, segH, 1.5f);
                // subtle highlight on top edge
                canvas.Alpha     = 0.30f;
                canvas.FillColor = Colors.White;
                canvas.FillRoundedRectangle(x + 1, sy, w - 2, segH * 0.28f, 1f);
            }
            else
            {
                Color offColor = sFrac < GreenEnd  ? Color.FromRgb(0,  38,  6)
                               : sFrac < YellowEnd ? Color.FromRgb(40, 33,  0)
                                                   : Color.FromRgb(40,  6,  4);
                canvas.Alpha     = 1f;
                canvas.FillColor = offColor;
                canvas.FillRoundedRectangle(x, sy, w, segH, 1.5f);
            }
        }

        canvas.Alpha = 1f;

        // Thin reflective border around the whole bar column
        canvas.StrokeColor     = Color.FromRgba(255, 255, 255, 18);
        canvas.StrokeSize      = 0.8f;
        canvas.DrawRoundedRectangle(x - 1, y - 1, w + 2, h + 2, 3f);
    }

    private static void DrawSegmentGlow(ICanvas canvas,
        float x, float sy, float w, float segH, Color color, float alpha, float spread)
    {
        canvas.Alpha     = alpha;
        canvas.FillColor = color;
        canvas.FillRoundedRectangle(
            x - spread, sy - spread * 0.5f,
            w + spread * 2f, segH + spread,
            2.5f);
    }

    // ── dB scale ──────────────────────────────────────────────────────────

    private static readonly (string Label, float Frac)[] ScaleMarks =
    [
        ("+3",  1.000f),
        ("0",   0.900f),
        ("-3",  0.800f),
        ("-6",  0.690f),
        ("-10", 0.560f),
        ("-20", 0.320f),
        ("-40", 0.080f),
    ];

    private static void DrawScale(ICanvas canvas,
        float x, float y, float w, float h, bool alignRight)
    {
        canvas.FontSize  = 8.5f;
        canvas.FontColor = Color.FromRgb(100, 105, 160);
        canvas.StrokeColor = Color.FromRgba(255, 255, 255, 25);
        canvas.StrokeSize  = 0.8f;

        foreach (var (label, frac) in ScaleMarks)
        {
            float ly = y + h * (1f - frac);

            // tick mark
            float tx1 = alignRight ? x + w - 6f : x;
            float tx2 = alignRight ? x + w       : x + 6f;
            canvas.DrawLine(tx1, ly, tx2, ly);

            // label
            float lx = alignRight ? x + w - 8f : x + 8f;
            canvas.DrawString(label, lx, ly + 3.5f,
                alignRight ? HorizontalAlignment.Right : HorizontalAlignment.Left);
        }
    }

    // ── channel labels & dB readout ───────────────────────────────────────

    private static void DrawChannelLabel(ICanvas canvas, string text, float cx, float cy)
    {
        canvas.FontSize  = 12f;
        canvas.FontColor = Color.FromRgb(150, 155, 215);
        canvas.DrawString(text, cx, cy, HorizontalAlignment.Center);
    }

    private static void DrawDbReadout(ICanvas canvas, float amp, float cx, float cy)
    {
        float db   = amp > 0.001f ? 20f * MathF.Log10(amp) : -60f;
        string txt = db >= 0 ? $"+{db:F1}" : $"{db:F1}";

        canvas.FontSize  = 9.5f;
        canvas.FontColor = amp > 0.85f ? Color.FromRgb(255,  75,  60)
                         : amp > 0.69f ? Color.FromRgb(255, 210,   0)
                                       : Color.FromRgb(  0, 210,  55);
        canvas.DrawString(txt, cx, cy, HorizontalAlignment.Center);
    }

    // ── background ────────────────────────────────────────────────────────

    private static void DrawBackground(ICanvas canvas, RectF rect)
    {
        // Very dark blue-black panel
        canvas.FillColor = Color.FromRgb(7, 8, 16);
        canvas.FillRectangle(rect);

        // Subtle horizontal grid
        canvas.StrokeColor = Color.FromRgba(255, 255, 255, 7);
        canvas.StrokeSize  = 0.5f;
        for (int i = 1; i < 10; i++)
        {
            float gy = rect.Top + rect.Height * i / 10f;
            canvas.DrawLine(rect.Left, gy, rect.Right, gy);
        }

        // Faint outer vignette border
        canvas.StrokeColor = Color.FromRgba(80, 85, 160, 40);
        canvas.StrokeSize  = 2f;
        canvas.DrawRectangle(rect);
    }
}
