using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EventMarkedWaveformView : GraphicsView, IDrawable
{
    public static readonly BindableProperty LevelsProperty = BindableProperty.Create(
        nameof(Levels),
        typeof(IReadOnlyList<float>),
        typeof(EventMarkedWaveformView),
        defaultValue: Array.Empty<float>(),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty MarkersProperty = BindableProperty.Create(
        nameof(Markers),
        typeof(IReadOnlyList<EventWaveformMarker>),
        typeof(EventMarkedWaveformView),
        defaultValue: Array.Empty<EventWaveformMarker>(),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty WaveColorProperty = BindableProperty.Create(
        nameof(WaveColor),
        typeof(Color),
        typeof(EventMarkedWaveformView),
        Color.FromArgb("#5F8F88"),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty BaselineColorProperty = BindableProperty.Create(
        nameof(BaselineColor),
        typeof(Color),
        typeof(EventMarkedWaveformView),
        Color.FromArgb("#ECF1F0"),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty MarkerColorProperty = BindableProperty.Create(
        nameof(MarkerColor),
        typeof(Color),
        typeof(EventMarkedWaveformView),
        Color.FromArgb("#DC2626"),
        propertyChanged: OnDrawablePropertyChanged);

    public EventMarkedWaveformView()
    {
        Drawable = this;
        HeightRequest = 118;
    }

    public IReadOnlyList<float> Levels
    {
        get => (IReadOnlyList<float>)(GetValue(LevelsProperty) ?? Array.Empty<float>());
        set => SetValue(LevelsProperty, value);
    }

    public IReadOnlyList<EventWaveformMarker> Markers
    {
        get => (IReadOnlyList<EventWaveformMarker>)(GetValue(MarkersProperty) ?? Array.Empty<EventWaveformMarker>());
        set => SetValue(MarkersProperty, value);
    }

    public Color WaveColor
    {
        get => (Color)GetValue(WaveColorProperty);
        set => SetValue(WaveColorProperty, value);
    }

    public Color BaselineColor
    {
        get => (Color)GetValue(BaselineColorProperty);
        set => SetValue(BaselineColorProperty, value);
    }

    public Color MarkerColor
    {
        get => (Color)GetValue(MarkerColorProperty);
        set => SetValue(MarkerColorProperty, value);
    }

    private static void OnDrawablePropertyChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is EventMarkedWaveformView view)
            view.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Antialias = true;

        float width = dirtyRect.Width;
        float height = dirtyRect.Height;
        float midY = dirtyRect.Center.Y;
        float top = dirtyRect.Top + 4f;
        float bottom = dirtyRect.Bottom - 4f;
        float playableHalfHeight = Math.Max(10f, (height / 2f) - 8f);

        canvas.StrokeColor = BaselineColor;
        canvas.StrokeSize = 1f;
        canvas.DrawLine(0f, midY, width, midY);

        var levels = Levels;
        if (levels is not null && levels.Count > 0)
        {
            int count = levels.Count;
            float spacing = 1f;
            float rawBarWidth = (width - (spacing * Math.Max(0, count - 1))) / Math.Max(1, count);
            float barWidth = Math.Max(1f, rawBarWidth);
            float step = barWidth + spacing;

            canvas.FillColor = WaveColor;
            for (int i = 0; i < count; i++)
            {
                float normalized = Math.Clamp(levels[i], 0.04f, 1f);
                float halfBarHeight = Math.Max(2f, normalized * playableHalfHeight);
                float x = i * step;
                float y = midY - halfBarHeight;
                float totalHeight = halfBarHeight * 2f;
                canvas.FillRoundedRectangle(x, y, barWidth, totalHeight, 1f);
            }
        }

        var markers = Markers;
        if (markers is not null && markers.Count > 0)
        {
            canvas.FillColor = MarkerColor;
            foreach (var marker in markers)
            {
                float startRatio = Math.Clamp((float)marker.StartRatio, 0f, 1f);
                float endRatio = Math.Clamp((float)marker.EndRatio, startRatio, 1f);
                float x1 = startRatio * width;
                float x2 = Math.Max(x1 + 2f, endRatio * width);
                float markerWidth = Math.Max(2f, x2 - x1);
                canvas.FillRoundedRectangle(x1, top, markerWidth, bottom - top, 1f);
            }
        }

        canvas.RestoreState();
    }
}

public sealed class EventWaveformMarker
{
    public double StartRatio { get; init; }
    public double EndRatio { get; init; }
    public string Label { get; init; } = string.Empty;
    public double? Confidence { get; init; }
}
