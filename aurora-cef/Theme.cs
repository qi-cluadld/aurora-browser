namespace AuroraCef;

public static class AppTheme
{
    public static bool IsDark =>
        string.Equals(AppData.Settings.Theme, "dark", StringComparison.OrdinalIgnoreCase);

    public static string AccentName =>
        (AppData.Settings.Accent ?? "blue").ToLowerInvariant() switch
        {
            "green" => "green",
            "purple" => "purple",
            "orange" => "orange",
            _ => "blue",
        };

    public static Color Window =>
        IsDark ? Color.FromArgb(32, 33, 36) : Color.White;

    public static Color Surface =>
        IsDark ? Color.FromArgb(41, 42, 45) : Color.White;

    public static Color TabStrip =>
        IsDark ? Color.FromArgb(24, 25, 27) : Color.FromArgb(222, 225, 230);

    public static Color TabSelected =>
        IsDark ? Color.FromArgb(50, 52, 56) : Color.White;

    public static Color TabHover =>
        IsDark ? Color.FromArgb(40, 42, 46) : Color.FromArgb(211, 214, 218);

    public static Color Text =>
        IsDark ? Color.FromArgb(232, 234, 237) : Color.FromArgb(32, 33, 36);

    public static Color Muted =>
        IsDark ? Color.FromArgb(154, 160, 166) : Color.FromArgb(95, 99, 104);

    public static Color Subtle =>
        IsDark ? Color.FromArgb(128, 134, 139) : Color.FromArgb(128, 134, 139);

    public static Color Icon =>
        IsDark ? Color.FromArgb(189, 193, 198) : Color.FromArgb(95, 99, 104);

    public static Color IconDisabled =>
        IsDark ? Color.FromArgb(95, 99, 104) : Color.FromArgb(198, 201, 204);

    public static Color Hover =>
        IsDark ? Color.FromArgb(60, 64, 67) : Color.FromArgb(241, 243, 244);

    public static Color TabCloseHover =>
        IsDark ? Color.FromArgb(68, 71, 75) : Color.FromArgb(218, 220, 224);

    public static Color Omnibox =>
        IsDark ? Color.FromArgb(48, 49, 52) : Color.FromArgb(241, 243, 244);

    public static Color OmniboxFocus =>
        IsDark ? Color.FromArgb(32, 33, 36) : Color.White;

    public static Color Border =>
        IsDark ? Color.FromArgb(95, 99, 104) : Color.FromArgb(218, 220, 224);

    public static Color Menu =>
        IsDark ? Color.FromArgb(41, 42, 45) : Color.White;

    public static Color MenuHover =>
        IsDark ? Color.FromArgb(60, 64, 67) : Color.FromArgb(241, 243, 244);

    public static Color MenuBorder =>
        IsDark ? Color.FromArgb(95, 99, 104) : Color.FromArgb(218, 220, 224);

    public static Color Accent => AccentName switch
    {
        "green" => IsDark ? Color.FromArgb(129, 201, 149) : Color.FromArgb(24, 128, 56),
        "purple" => IsDark ? Color.FromArgb(197, 138, 249) : Color.FromArgb(124, 58, 237),
        "orange" => IsDark ? Color.FromArgb(252, 173, 112) : Color.FromArgb(213, 110, 12),
        _ => IsDark ? Color.FromArgb(138, 180, 248) : Color.FromArgb(26, 115, 232),
    };

    public static Color AccentDeep => AccentName switch
    {
        "green" => IsDark ? Color.FromArgb(76, 175, 80) : Color.FromArgb(13, 101, 45),
        "purple" => IsDark ? Color.FromArgb(150, 90, 220) : Color.FromArgb(91, 33, 182),
        "orange" => IsDark ? Color.FromArgb(230, 126, 34) : Color.FromArgb(180, 83, 9),
        _ => IsDark ? Color.FromArgb(91, 155, 245) : Color.FromArgb(11, 87, 208),
    };

    public static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
