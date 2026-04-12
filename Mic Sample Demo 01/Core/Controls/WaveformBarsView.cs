using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public sealed class WaveformBarsView : GraphicsView, IDrawable
{
    public static readonly BindableProperty LevelsProperty = BindableProperty.Create(
        nameof(Levels),
        typeof(IReadOnlyList<float>),
        typeof(WaveformBarsView),
        defaultValue: Array.Empty<float>(),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress),
        typeof(double),
        typeof(WaveformBarsView),
        0d,
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty ActiveColorProperty = BindableProperty.Create(
        nameof(ActiveColor),
        typeof(Color),
        typeof(WaveformBarsView),
        Colors.SeaGreen,
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty InactiveColorProperty = BindableProperty.Create(
        nameof(InactiveColor),
        typeof(Color),
        typeof(WaveformBarsView),
        Color.FromArgb("#D7DFDE"),
        propertyChanged: OnDrawablePropertyChanged);

    public static readonly BindableProperty BaselineColorProperty = BindableProperty.Create(
        nameof(BaselineColor),
        typeof(Color),
        typeof(WaveformBarsView),
        Color.FromArgb("#ECF1F0"),
        propertyChanged: OnDrawablePropertyChanged);

    public WaveformBarsView()
    {
        Drawable = this;
        HeightRequest = 92;
    }

    public IReadOnlyList<float> Levels
    {
        get => (IReadOnlyList<float>)(GetValue(LevelsProperty) ?? Array.Empty<float>());
        set => SetValue(LevelsProperty, value);
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Color ActiveColor
    {
        get => (Color)GetValue(ActiveColorProperty);
        set => SetValue(ActiveColorProperty, value);
    }

    public Color InactiveColor
    {
        get => (Color)GetValue(InactiveColorProperty);
        set => SetValue(InactiveColorProperty, value);
    }

    public Color BaselineColor
    {
        get => (Color)GetValue(BaselineColorProperty);
        set => SetValue(BaselineColorProperty, value);
    }

    private static void OnDrawablePropertyChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is WaveformBarsView view)
            view.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.Antialias = true;

        float width = dirtyRect.Width;
        float height = dirtyRect.Height;
        float midY = dirtyRect.Center.Y;

        canvas.StrokeColor = BaselineColor;
        canvas.StrokeSize = 1;
        canvas.DrawLine(0, midY, width, midY);

        var levels = Levels;
        if (levels is null || levels.Count == 0)
        {
            canvas.RestoreState();
            return;
        }

        int count = levels.Count;
        float spacing = 1.25f;
        float rawBarWidth = (width - (spacing * (count - 1))) / count;
        float barWidth = Math.Max(1f, rawBarWidth);
        float step = barWidth + spacing;
        float playableHalfHeight = Math.Max(10f, (height / 2f) - 6f);
        int activeBars = (int)Math.Round(Math.Clamp(Progress, 0d, 1d) * count, MidpointRounding.AwayFromZero);

        for (int i = 0; i < count; i++)
        {
            float normalized = Math.Clamp(levels[i], 0.04f, 1f);
            float halfBarHeight = Math.Max(2.5f, normalized * playableHalfHeight);
            float x = i * step;
            float y = midY - halfBarHeight;
            float totalHeight = halfBarHeight * 2f;

            canvas.FillColor = i < activeBars ? ActiveColor : InactiveColor;
            canvas.FillRoundedRectangle(x, y, barWidth, totalHeight, 1.25f);
        }

        canvas.RestoreState();
    }
}