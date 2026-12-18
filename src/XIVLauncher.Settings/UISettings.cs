namespace XIVLauncher.Settings;

public sealed class UISettings
{
    public const double DEFAULT_BACKGROUND_OPACITY = 0.45;
    public const double DEFAULT_CARD_OPACITY       = 0.85;
    public const double MIN_CARD_OPACITY           = 0.25;

    /// <summary>主窗口位置和状态</summary>
    public WindowPlacement? MainWindowPlacement { get; set; }

    /// <summary>界面外观模式</summary>
    public AppearanceMode AppearanceMode { get; set; } = AppearanceMode.Dark;

    /// <summary>界面主题色</summary>
    public ThemeAccent Accent { get; set; } = ThemeAccent.Orange;

    /// <summary>自定义主题色</summary>
    public string? CustomAccentColor { get; set; }

    /// <summary>自定义背景图片路径（托管相对路径或绝对路径）</summary>
    public string? BackgroundImagePath { get; set; }

    /// <summary>背景图片可见度（0.0 ~ 1.0）</summary>
    public double BackgroundOpacity { get; set; } = DEFAULT_BACKGROUND_OPACITY;

    /// <summary>前景卡片不透明度（0.25 ~ 1.0）</summary>
    public double CardOpacity { get; set; } = DEFAULT_CARD_OPACITY;

    public static double ClampBackgroundOpacity(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : DEFAULT_BACKGROUND_OPACITY;

    public static double ClampCardOpacity(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, MIN_CARD_OPACITY, 1.0) : DEFAULT_CARD_OPACITY;

    public static bool TryNormalizeColorCode(string? raw, out string normalized, bool allowShort = true)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var span = raw.AsSpan().Trim();
        if (span.StartsWith("#"))
            span = span[1..];

        if (span.Length != 6 && !(allowShort && span.Length == 3))
            return false;

        foreach (var ch in span)
        {
            if (!char.IsAsciiHexDigit(ch))
                return false;
        }

        if (span.Length == 3)
        {
            Span<char> expanded = stackalloc char[7];
            expanded[0] = '#';
            expanded[1] = char.ToUpperInvariant(span[0]);
            expanded[2] = expanded[1];
            expanded[3] = char.ToUpperInvariant(span[1]);
            expanded[4] = expanded[3];
            expanded[5] = char.ToUpperInvariant(span[2]);
            expanded[6] = expanded[5];
            normalized  = new string(expanded);
            return true;
        }

        normalized = $"#{span.ToString().ToUpperInvariant()}";
        return true;
    }
}
