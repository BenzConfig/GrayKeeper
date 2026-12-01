using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;

namespace GrayKeeper.Controls;

public partial class RollingNumberTextBlock : UserControl
{
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");
    private const double DigitHeight = 20.0;
    private const double DigitWidth = 9.0; // Фиксированная ширина ячейки для FontSize 14, чтобы цифры не прыгали
    private string _lastFormatted = string.Empty;
    private bool _isInitialized;

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(decimal),
            typeof(RollingNumberTextBlock),
            new PropertyMetadata(0m, OnValueChanged));

    public decimal Value
    {
        get => (decimal)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public RollingNumberTextBlock()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized)
        {
            _isInitialized = true;
            RenderNumber(Value, animate: false);
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RollingNumberTextBlock control)
        {
            if (!control._isInitialized)
                return;

            control.RenderNumber((decimal)e.NewValue, animate: true);
        }
    }

    private void RenderNumber(decimal newValue, bool animate)
    {
        string formatted = newValue.ToString("#,##0.##", RuCulture);

        if (formatted == _lastFormatted && DigitsPanel.Children.Count > 0)
            return;

        var oldDigits = ExtractDigitsRightToLeft(_lastFormatted);
        _lastFormatted = formatted;

        DigitsPanel.Children.Clear();

        int totalDigits = 0;
        foreach (char c in formatted)
            if (char.IsDigit(c)) totalDigits++;

        int digitIndexFromLeft = 0;

        for (int i = 0; i < formatted.Length; i++)
        {
            char ch = formatted[i];

            if (char.IsDigit(ch))
            {
                int targetDigit = ch - '0';
                int indexFromRight = totalDigits - 1 - digitIndexFromLeft;
                int startDigit = oldDigits.TryGetValue(indexFromRight, out int prev) ? prev : 0;

                DigitsPanel.Children.Add(CreateDigitReel(startDigit, targetDigit, animate, indexFromRight));
                digitIndexFromLeft++;
            }
            else
            {
                DigitsPanel.Children.Add(CreateStaticChar(ch, animate));
            }
        }
    }

    private FrameworkElement CreateDigitReel(int startDigit, int targetDigit, bool animate, int indexFromRight)
    {
        var viewport = new Canvas
        {
            Width = DigitWidth,
            Height = DigitHeight,
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center
        };

        var reel = new StackPanel
        {
            Width = DigitWidth,
            Orientation = Orientation.Vertical
        };

        for (int loop = 0; loop < 2; loop++)
        {
            for (int d = 0; d <= 9; d++)
            {
                var tb = new TextBlock
                {
                    Text = d.ToString(),
                    Width = DigitWidth,
                    Height = DigitHeight,
                    FontFamily = FontFamily,
                    FontSize = FontSize,
                    FontWeight = FontWeight,
                    LineHeight = DigitHeight,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    TextAlignment = TextAlignment.Center
                };
                tb.SetBinding(TextBlock.ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });
                reel.Children.Add(tb);
            }
        }

        int targetIndex = (animate && startDigit != targetDigit) ? (10 + targetDigit) : targetDigit;
        double startY = -startDigit * DigitHeight;
        double targetY = -targetIndex * DigitHeight;

        Canvas.SetLeft(reel, 0);
        Canvas.SetTop(reel, animate ? startY : targetY);
        viewport.Children.Add(reel);

        if (animate && startDigit != targetDigit)
        {
            double durationMs = 900 + Math.Min(indexFromRight, 5) * 150;

            var anim = new DoubleAnimation
            {
                From = startY,
                To = targetY,
                Duration = TimeSpan.FromMilliseconds(durationMs),
                FillBehavior = FillBehavior.HoldEnd,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            reel.BeginAnimation(Canvas.TopProperty, anim);
        }

        return viewport;
    }

    private FrameworkElement CreateStaticChar(char ch, bool animate)
    {
        var tb = new TextBlock
        {
            Text = ch.ToString(),
            Height = DigitHeight,
            FontFamily = FontFamily,
            FontSize = FontSize,
            FontWeight = FontWeight,
            LineHeight = DigitHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetBinding(TextBlock.ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });

        if (animate)
        {
            tb.Opacity = 0;
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300))
            {
                FillBehavior = FillBehavior.HoldEnd
            };
            tb.BeginAnimation(OpacityProperty, fade);
        }

        return tb;
    }

    private static Dictionary<int, int> ExtractDigitsRightToLeft(string text)
    {
        var result = new Dictionary<int, int>();
        if (string.IsNullOrEmpty(text))
            return result;

        int posFromRight = 0;
        for (int i = text.Length - 1; i >= 0; i--)
        {
            if (char.IsDigit(text[i]))
            {
                result[posFromRight++] = text[i] - '0';
            }
        }
        return result;
    }
}
