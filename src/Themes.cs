using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

class ThemePalette
{
    public string Id;
    public string DisplayName;
    public bool IsDark;

    public Color BgWindow;
    public Color BgCard;
    public Color BgElevated;
    public Color BgCardHover;
    public Color BgInput;
    public Color BgInputFocus;
    public Color BgInputDis;
    public Color BgSecondaryBtn;
    public Color BgSecondaryHover;
    public Color BgSecondaryPress;

    public Color BorderSubtle;
    public Color BorderInput;

    public Color TextPrimary;
    public Color TextSecondary;
    public Color TextMuted;

    public Color Accent;
    public Color AccentHover;
    public Color AccentPressed;
    public Color AccentText;
    public Color AccentSoft;

    public Color Success;
    public Color SuccessSoft;
    public Color Warning;
    public Color WarningSoft;
    public Color Danger;
    public Color DangerHover;
    public Color DangerPressed;
    public Color DangerSoft;
}

static class Theme
{
    public static readonly ThemePalette[] All = new ThemePalette[]
    {
        new ThemePalette
        {
            Id = "obsidian-amber",
            DisplayName = "Obsidian Amber",
            IsDark = true,
            BgWindow         = Color.FromArgb(10, 11, 14),     // #0A0B0E
            BgCard           = Color.FromArgb(18, 20, 26),     // #12141A
            BgElevated       = Color.FromArgb(24, 27, 35),     // #181B23
            BgCardHover      = Color.FromArgb(28, 31, 40),     // #1C1F28
            BgInput          = Color.FromArgb(13, 15, 20),     // #0D0F14
            BgInputFocus     = Color.FromArgb(16, 19, 25),     // #101319
            BgInputDis       = Color.FromArgb(16, 17, 22),     // #101116
            BgSecondaryBtn   = Color.FromArgb(28, 31, 40),
            BgSecondaryHover = Color.FromArgb(39, 43, 54),
            BgSecondaryPress = Color.FromArgb(22, 25, 32),
            BorderSubtle     = Color.FromArgb(34, 38, 48),     // #222630
            BorderInput      = Color.FromArgb(46, 51, 64),     // #2E3340
            TextPrimary      = Color.FromArgb(245, 245, 244),  // #F5F5F4
            TextSecondary    = Color.FromArgb(164, 170, 184),  // #A4AAB8
            TextMuted        = Color.FromArgb(108, 115, 130),  // #6C7382
            Accent           = Color.FromArgb(245, 165, 36),   // #F5A524 (projector amber)
            AccentHover      = Color.FromArgb(251, 184, 72),   // #FBB848
            AccentPressed    = Color.FromArgb(217, 138, 18),   // #D98A12
            AccentText       = Color.FromArgb(18, 14, 6),
            AccentSoft       = Color.FromArgb(32, 245, 165, 36),
            Success          = Color.FromArgb(45, 212, 159),   // #2DD49F
            SuccessSoft      = Color.FromArgb(30, 45, 212, 159),
            Warning          = Color.FromArgb(251, 191, 36),   // #FBBF24
            WarningSoft      = Color.FromArgb(30, 251, 191, 36),
            Danger           = Color.FromArgb(240, 82, 82),    // #F05252
            DangerHover      = Color.FromArgb(248, 107, 107),
            DangerPressed    = Color.FromArgb(210, 60, 60),
            DangerSoft       = Color.FromArgb(32, 240, 82, 82)
        },
        new ThemePalette
        {
            Id = "midnight-ice",
            DisplayName = "Midnight Ice",
            IsDark = true,
            BgWindow         = Color.FromArgb(9, 13, 20),
            BgCard           = Color.FromArgb(16, 22, 32),
            BgElevated       = Color.FromArgb(22, 30, 44),
            BgCardHover      = Color.FromArgb(25, 34, 49),
            BgInput          = Color.FromArgb(11, 16, 25),
            BgInputFocus     = Color.FromArgb(14, 20, 31),
            BgInputDis       = Color.FromArgb(14, 19, 28),
            BgSecondaryBtn   = Color.FromArgb(24, 33, 48),
            BgSecondaryHover = Color.FromArgb(34, 46, 66),
            BgSecondaryPress = Color.FromArgb(19, 27, 40),
            BorderSubtle     = Color.FromArgb(31, 43, 61),
            BorderInput      = Color.FromArgb(43, 58, 82),
            TextPrimary      = Color.FromArgb(240, 246, 252),
            TextSecondary    = Color.FromArgb(152, 169, 194),
            TextMuted        = Color.FromArgb(98, 116, 142),
            Accent           = Color.FromArgb(56, 189, 248),   // #38BDF8
            AccentHover      = Color.FromArgb(100, 206, 252),
            AccentPressed    = Color.FromArgb(14, 165, 233),
            AccentText       = Color.FromArgb(6, 18, 28),
            AccentSoft       = Color.FromArgb(32, 56, 189, 248),
            Success          = Color.FromArgb(52, 211, 153),
            SuccessSoft      = Color.FromArgb(30, 52, 211, 153),
            Warning          = Color.FromArgb(251, 191, 36),
            WarningSoft      = Color.FromArgb(30, 251, 191, 36),
            Danger           = Color.FromArgb(248, 113, 113),
            DangerHover      = Color.FromArgb(252, 134, 134),
            DangerPressed    = Color.FromArgb(220, 76, 76),
            DangerSoft       = Color.FromArgb(32, 248, 113, 113)
        },
        new ThemePalette
        {
            Id = "theater-crimson",
            DisplayName = "Theater Crimson",
            IsDark = true,
            BgWindow         = Color.FromArgb(12, 9, 11),
            BgCard           = Color.FromArgb(22, 16, 19),
            BgElevated       = Color.FromArgb(30, 21, 25),
            BgCardHover      = Color.FromArgb(34, 24, 29),
            BgInput          = Color.FromArgb(16, 11, 14),
            BgInputFocus     = Color.FromArgb(20, 14, 17),
            BgInputDis       = Color.FromArgb(18, 13, 16),
            BgSecondaryBtn   = Color.FromArgb(35, 25, 30),
            BgSecondaryHover = Color.FromArgb(48, 34, 41),
            BgSecondaryPress = Color.FromArgb(28, 20, 24),
            BorderSubtle     = Color.FromArgb(46, 33, 40),
            BorderInput      = Color.FromArgb(62, 44, 53),
            TextPrimary      = Color.FromArgb(250, 244, 246),
            TextSecondary    = Color.FromArgb(182, 158, 168),
            TextMuted        = Color.FromArgb(126, 102, 113),
            Accent           = Color.FromArgb(244, 63, 94),    // #F43F5E
            AccentHover      = Color.FromArgb(251, 95, 122),
            AccentPressed    = Color.FromArgb(215, 36, 68),
            AccentText       = Color.White,
            AccentSoft       = Color.FromArgb(32, 244, 63, 94),
            Success          = Color.FromArgb(52, 211, 153),
            SuccessSoft      = Color.FromArgb(30, 52, 211, 153),
            Warning          = Color.FromArgb(251, 191, 36),
            WarningSoft      = Color.FromArgb(30, 251, 191, 36),
            Danger           = Color.FromArgb(251, 113, 133),
            DangerHover      = Color.FromArgb(253, 138, 155),
            DangerPressed    = Color.FromArgb(225, 75, 98),
            DangerSoft       = Color.FromArgb(32, 251, 113, 133)
        },
        new ThemePalette
        {
            Id = "studio-light",
            DisplayName = "Studio Light",
            IsDark = false,
            BgWindow         = Color.FromArgb(243, 244, 246),  // #F3F4F6
            BgCard           = Color.FromArgb(255, 255, 255),  // #FFFFFF
            BgElevated       = Color.FromArgb(249, 250, 251),  // #F9FAFB
            BgCardHover      = Color.FromArgb(241, 243, 246),
            BgInput          = Color.FromArgb(248, 249, 251),
            BgInputFocus     = Color.FromArgb(255, 255, 255),
            BgInputDis       = Color.FromArgb(238, 240, 244),
            BgSecondaryBtn   = Color.FromArgb(241, 243, 246),
            BgSecondaryHover = Color.FromArgb(229, 232, 238),
            BgSecondaryPress = Color.FromArgb(218, 222, 230),
            BorderSubtle     = Color.FromArgb(226, 229, 235),
            BorderInput      = Color.FromArgb(207, 212, 221),
            TextPrimary      = Color.FromArgb(15, 23, 42),
            TextSecondary    = Color.FromArgb(71, 85, 105),
            TextMuted        = Color.FromArgb(124, 135, 152),
            Accent           = Color.FromArgb(217, 119, 6),    // #D97706
            AccentHover      = Color.FromArgb(234, 136, 18),
            AccentPressed    = Color.FromArgb(180, 96, 4),
            AccentText       = Color.White,
            AccentSoft       = Color.FromArgb(28, 217, 119, 6),
            Success          = Color.FromArgb(5, 150, 105),
            SuccessSoft      = Color.FromArgb(24, 5, 150, 105),
            Warning          = Color.FromArgb(217, 119, 6),
            WarningSoft      = Color.FromArgb(24, 217, 119, 6),
            Danger           = Color.FromArgb(220, 38, 38),
            DangerHover      = Color.FromArgb(239, 68, 68),
            DangerPressed    = Color.FromArgb(185, 28, 28),
            DangerSoft       = Color.FromArgb(24, 220, 38, 38)
        }
    };

    public static ThemePalette Current = All[0];
    public static event Action ThemeChanged = delegate { };

    public static void SetTheme(string id)
    {
        for (int i = 0; i < All.Length; i++)
        {
            if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                Current = All[i];
                ThemeChanged();
                return;
            }
        }
    }

    public static bool IsDark { get { return Current.IsDark; } }
    public static Color BgWindow { get { return Current.BgWindow; } }
    public static Color BgCard { get { return Current.BgCard; } }
    public static Color BgElevated { get { return Current.BgElevated; } }
    public static Color BgCardHover { get { return Current.BgCardHover; } }
    public static Color BgInput { get { return Current.BgInput; } }
    public static Color BgInputFocus { get { return Current.BgInputFocus; } }
    public static Color BgInputDis { get { return Current.BgInputDis; } }
    public static Color SecondaryBtn { get { return Current.BgSecondaryBtn; } }
    public static Color SecondaryBtnHover { get { return Current.BgSecondaryHover; } }
    public static Color SecondaryBtnPress { get { return Current.BgSecondaryPress; } }

    public static Color BorderSubtle { get { return Current.BorderSubtle; } }
    public static Color BorderInput { get { return Current.BorderInput; } }
    public static Color BorderFocus { get { return Current.Accent; } }

    public static Color TextPrimary { get { return Current.TextPrimary; } }
    public static Color TextSecondary { get { return Current.TextSecondary; } }
    public static Color TextMuted { get { return Current.TextMuted; } }

    public static Color Accent { get { return Current.Accent; } }
    public static Color AccentHover { get { return Current.AccentHover; } }
    public static Color AccentPressed { get { return Current.AccentPressed; } }
    public static Color AccentText { get { return Current.AccentText; } }
    public static Color AccentSoft { get { return Current.AccentSoft; } }

    public static Color Success { get { return Current.Success; } }
    public static Color SuccessSoft { get { return Current.SuccessSoft; } }
    public static Color Warning { get { return Current.Warning; } }
    public static Color WarningSoft { get { return Current.WarningSoft; } }
    public static Color Danger { get { return Current.Danger; } }
    public static Color DangerHover { get { return Current.DangerHover; } }
    public static Color DangerPressed { get { return Current.DangerPressed; } }
    public static Color DangerSoft { get { return Current.DangerSoft; } }

    static readonly Color[] AvatarPalette = new Color[]
    {
        Color.FromArgb(245, 165, 36),
        Color.FromArgb(45, 212, 159),
        Color.FromArgb(56, 189, 248),
        Color.FromArgb(167, 139, 250),
        Color.FromArgb(244, 114, 182),
        Color.FromArgb(251, 146, 60),
        Color.FromArgb(52, 211, 153),
        Color.FromArgb(248, 113, 113)
    };

    public static Color AvatarColor(string name)
    {
        if (string.IsNullOrEmpty(name)) return AvatarPalette[0];
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < name.Length; i++)
                hash = hash * 31 + char.ToLowerInvariant(name[i]);
            return AvatarPalette[Math.Abs(hash) % AvatarPalette.Length];
        }
    }

    public static Font FontUI(float size, FontStyle style)
    {
        return new Font("Segoe UI", size, style, GraphicsUnit.Point);
    }

    public static Font FontMono(float size, FontStyle style)
    {
        return new Font("Consolas", size, style, GraphicsUnit.Point);
    }

    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
        if (d <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }
        float x = bounds.X, y = bounds.Y, w = bounds.Width, h = bounds.Height;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, RectangleF r, float radius, Color color)
    {
        using (var path = RoundedRect(r, radius))
        using (var brush = new SolidBrush(color))
            g.FillPath(brush, path);
    }

    public static void DrawRounded(Graphics g, RectangleF r, float radius, Color color, float width)
    {
        using (var path = RoundedRect(r, radius))
        using (var pen = new Pen(color, width))
            g.DrawPath(pen, path);
    }

    public static void SetupGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();

    public static void ApplyTitleBar(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        int dark = IsDark ? 1 : 0;
        if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
            DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
    }

    public static Icon CreateAppIcon()
    {
        using (var bmp = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var path = RoundedRect(new RectangleF(1, 1, 30, 30), 8))
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                AccentHover, AccentPressed, 45f))
            {
                g.FillPath(bg, path);
            }
            var triangle = new PointF[]
            {
                new PointF(12f, 9.5f),
                new PointF(23f, 16f),
                new PointF(12f, 22.5f)
            };
            using (var ink = new SolidBrush(AccentText))
                g.FillPolygon(ink, triangle);
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}
