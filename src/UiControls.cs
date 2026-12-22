using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

enum ButtonVariant { Primary, Secondary, Danger, Ghost, Success, AccentOutline }

enum ButtonIcon
{
    None, Copy, Check, Refresh, Play, Pause, Back10, Forward10, Open, Focus,
    Gear, ChevronDown, ChevronUp, Search, Send, Mini, Expand, Share, Trash,
    Close, Ready, Clock
}

class ModernButton : Control
{
    ButtonVariant variant = ButtonVariant.Secondary;
    ButtonIcon icon = ButtonIcon.None;
    bool hovered, pressed, focused;
    int cornerRadius = 8;

    public ButtonVariant Variant { get { return variant; } set { variant = value; Invalidate(); } }
    public ButtonIcon IconKind { get { return icon; } set { icon = value; Invalidate(); } }
    public int CornerRadius { get { return cornerRadius; } set { cornerRadius = value; Invalidate(); } }

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor |
            ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        Font = Theme.FontUI(9f, FontStyle.Regular);
        Size = new Size(96, 34);
        BackColor = Color.Transparent;
        TabStop = true;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled) { pressed = true; Focus(); Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { focused = true; Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { focused = false; pressed = false; Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
        {
            pressed = true; Invalidate(); e.Handled = true;
        }
        base.OnKeyDown(e);
    }
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
        {
            pressed = false; Invalidate(); OnClick(EventArgs.Empty); e.Handled = true;
        }
        base.OnKeyUp(e);
    }

    public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);

        Color fill = Theme.SecondaryBtn;
        Color border = Theme.BorderInput;
        Color fg = Theme.TextPrimary;
        bool drawBorder = true;

        if (!Enabled)
        {
            fill = Theme.BgInputDis;
            border = Theme.BorderSubtle;
            fg = Theme.TextMuted;
            drawBorder = variant != ButtonVariant.Ghost;
        }
        else
        {
            switch (variant)
            {
                case ButtonVariant.Primary:
                    fill = pressed ? Theme.AccentPressed : hovered ? Theme.AccentHover : Theme.Accent;
                    fg = Theme.AccentText;
                    drawBorder = false;
                    break;
                case ButtonVariant.AccentOutline:
                    fill = pressed ? Color.FromArgb(48, Theme.Accent) : hovered ? Color.FromArgb(36, Theme.Accent) : Theme.AccentSoft;
                    border = Color.FromArgb(120, Theme.Accent);
                    fg = Theme.IsDark ? Theme.AccentHover : Theme.AccentPressed;
                    break;
                case ButtonVariant.Danger:
                    fill = pressed ? Theme.DangerPressed : hovered ? Theme.DangerHover : Theme.DangerSoft;
                    border = pressed || hovered ? fill : Color.FromArgb(100, Theme.Danger);
                    fg = pressed || hovered ? Color.White : Theme.Danger;
                    break;
                case ButtonVariant.Success:
                    fill = Theme.SuccessSoft;
                    border = Color.FromArgb(110, Theme.Success);
                    fg = Theme.Success;
                    break;
                case ButtonVariant.Ghost:
                    int hovA = Theme.IsDark ? 20 : 14;
                    int prsA = Theme.IsDark ? 36 : 24;
                    Color ov = Theme.IsDark ? Color.White : Color.Black;
                    fill = pressed ? Color.FromArgb(prsA, ov) : hovered ? Color.FromArgb(hovA, ov) : Color.Transparent;
                    fg = hovered ? Theme.TextPrimary : Theme.TextSecondary;
                    drawBorder = false;
                    break;
                default:
                    fill = pressed ? Theme.SecondaryBtnPress : hovered ? Theme.SecondaryBtnHover : Theme.SecondaryBtn;
                    border = hovered ? Theme.TextMuted : Theme.BorderInput;
                    fg = Theme.TextPrimary;
                    break;
            }
        }

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (fill.A > 0) Theme.FillRounded(g, rect, cornerRadius, fill);
        if (drawBorder && border.A > 0) Theme.DrawRounded(g, rect, cornerRadius, border, 1f);
        if (focused && Enabled)
            Theme.DrawRounded(g, new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f),
                Math.Max(4, cornerRadius - 1), Theme.BorderFocus, 1.25f);

        bool hasText = !string.IsNullOrEmpty(Text);
        bool hasIcon = icon != ButtonIcon.None;
        float iconSize = 13.5f;
        float gap = hasText && hasIcon ? 6f : 0f;
        Size textSize = hasText ? TextRenderer.MeasureText(Text, Font, new Size(Width, Height), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix) : Size.Empty;
        float totalW = (hasIcon ? iconSize : 0f) + gap + textSize.Width;
        float startX = (Width - totalW) / 2f;

        if (hasIcon)
        {
            DrawIcon(g, icon, new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize), fg);
            startX += iconSize + gap;
        }
        if (hasText)
        {
            var textRect = new Rectangle((int)Math.Round(startX), 0, Math.Max(1, textSize.Width + 2), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    public static void DrawIcon(Graphics g, ButtonIcon kind, RectangleF r, Color c)
    {
        float x = r.X, y = r.Y, w = r.Width, h = r.Height;
        using (var pen = new Pen(c, 1.45f))
        using (var brush = new SolidBrush(c))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;

            switch (kind)
            {
                case ButtonIcon.Copy:
                    g.DrawRectangle(pen, x + 4.3f, y + 4.3f, w - 5.8f, h - 5.8f);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 9.2f, y + 4.3f), new PointF(x + 9.2f, y + 1.5f),
                        new PointF(x + 1.5f, y + 1.5f), new PointF(x + 1.5f, y + 9.2f),
                        new PointF(x + 4.3f, y + 9.2f)
                    });
                    break;
                case ButtonIcon.Check:
                case ButtonIcon.Ready:
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 2.2f, y + 7.0f), new PointF(x + 5.5f, y + 10.4f),
                        new PointF(x + 11.4f, y + 3.2f)
                    });
                    break;
                case ButtonIcon.Refresh:
                    g.DrawArc(pen, x + 1.8f, y + 1.8f, w - 3.6f, h - 3.6f, 40, 285);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 8.6f, y + 1.8f), new PointF(x + 11.8f, y + 3.8f),
                        new PointF(x + 8.8f, y + 6.0f)
                    });
                    break;
                case ButtonIcon.Play:
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(x + 3.0f, y + 1.6f), new PointF(x + 11.6f, y + 6.8f),
                        new PointF(x + 3.0f, y + 12.0f)
                    });
                    break;
                case ButtonIcon.Pause:
                    g.FillRectangle(brush, x + 2.6f, y + 1.8f, 3.1f, h - 3.6f);
                    g.FillRectangle(brush, x + 7.9f, y + 1.8f, 3.1f, h - 3.6f);
                    break;
                case ButtonIcon.Back10:
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(x + 6.4f, y + 2.6f), new PointF(x + 1.5f, y + 6.8f), new PointF(x + 6.4f, y + 11.0f)
                    });
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(x + 12.0f, y + 2.6f), new PointF(x + 7.1f, y + 6.8f), new PointF(x + 12.0f, y + 11.0f)
                    });
                    break;
                case ButtonIcon.Forward10:
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(x + 1.5f, y + 2.6f), new PointF(x + 6.4f, y + 6.8f), new PointF(x + 1.5f, y + 11.0f)
                    });
                    g.FillPolygon(brush, new PointF[] {
                        new PointF(x + 7.1f, y + 2.6f), new PointF(x + 12.0f, y + 6.8f), new PointF(x + 7.1f, y + 11.0f)
                    });
                    break;
                case ButtonIcon.Open:
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 1.4f, y + 10.8f), new PointF(x + 1.4f, y + 2.8f),
                        new PointF(x + 5.2f, y + 2.8f), new PointF(x + 6.6f, y + 4.6f),
                        new PointF(x + 12.1f, y + 4.6f), new PointF(x + 12.1f, y + 10.8f),
                        new PointF(x + 1.4f, y + 10.8f)
                    });
                    break;
                case ButtonIcon.Focus:
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 6.8f, y + 2.2f), new PointF(x + 2.0f, y + 2.2f),
                        new PointF(x + 2.0f, y + 11.4f), new PointF(x + 11.2f, y + 11.4f),
                        new PointF(x + 11.2f, y + 6.6f)
                    });
                    g.DrawLine(pen, x + 6.4f, y + 7.0f, x + 11.8f, y + 1.6f);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 8.4f, y + 1.6f), new PointF(x + 11.8f, y + 1.6f), new PointF(x + 11.8f, y + 5.0f)
                    });
                    break;
                case ButtonIcon.ChevronDown:
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 2.8f, y + 5.0f), new PointF(x + 6.8f, y + 9.0f), new PointF(x + 10.8f, y + 5.0f)
                    });
                    break;
                case ButtonIcon.ChevronUp:
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + 2.8f, y + 8.8f), new PointF(x + 6.8f, y + 4.8f), new PointF(x + 10.8f, y + 8.8f)
                    });
                    break;
                case ButtonIcon.Search:
                    g.DrawEllipse(pen, x + 1.8f, y + 1.8f, 7.6f, 7.6f);
                    g.DrawLine(pen, x + 8.4f, y + 8.4f, x + 12.0f, y + 12.0f);
                    break;
                case ButtonIcon.Send:
                    g.DrawPolygon(pen, new PointF[] {
                        new PointF(x + 1.5f, y + 6.4f), new PointF(x + 12.2f, y + 1.6f),
                        new PointF(x + 7.6f, y + 12.2f), new PointF(x + 6.0f, y + 7.8f)
                    });
                    break;
                case ButtonIcon.Mini:
                    g.DrawRectangle(pen, x + 1.6f, y + 2.4f, w - 3.2f, h - 4.8f);
                    g.FillRectangle(brush, x + 6.8f, y + 6.8f, 4.0f, 3.0f);
                    break;
                case ButtonIcon.Expand:
                    g.DrawLines(pen, new PointF[] { new PointF(x + 2f, y + 5.5f), new PointF(x + 2f, y + 2f), new PointF(x + 5.5f, y + 2f) });
                    g.DrawLines(pen, new PointF[] { new PointF(x + 8f, y + 11.5f), new PointF(x + 11.5f, y + 11.5f), new PointF(x + 11.5f, y + 8f) });
                    g.DrawLine(pen, x + 2.2f, y + 2.2f, x + 5.8f, y + 5.8f);
                    g.DrawLine(pen, x + 11.3f, y + 11.3f, x + 7.7f, y + 7.7f);
                    break;
                case ButtonIcon.Share:
                    g.DrawEllipse(pen, x + 8.5f, y + 1.5f, 3.5f, 3.5f);
                    g.DrawEllipse(pen, x + 1.5f, y + 5.0f, 3.5f, 3.5f);
                    g.DrawEllipse(pen, x + 8.5f, y + 8.5f, 3.5f, 3.5f);
                    g.DrawLine(pen, x + 4.8f, y + 5.9f, x + 8.7f, y + 3.8f);
                    g.DrawLine(pen, x + 4.8f, y + 7.7f, x + 8.7f, y + 9.7f);
                    break;
                case ButtonIcon.Trash:
                    g.DrawLine(pen, x + 2f, y + 3.5f, x + 11.5f, y + 3.5f);
                    g.DrawRectangle(pen, x + 3.2f, y + 3.5f, 7.1f, 8.2f);
                    g.DrawLine(pen, x + 5.0f, y + 1.8f, x + 8.5f, y + 1.8f);
                    break;
                case ButtonIcon.Close:
                    g.DrawLine(pen, x + 3.0f, y + 3.0f, x + 10.5f, y + 10.5f);
                    g.DrawLine(pen, x + 10.5f, y + 3.0f, x + 3.0f, y + 10.5f);
                    break;
                case ButtonIcon.Gear:
                    g.DrawEllipse(pen, x + 4.5f, y + 4.5f, 4.5f, 4.5f);
                    for (int i = 0; i < 6; i++)
                    {
                        double ang = i * Math.PI / 3.0;
                        float cx = x + 6.75f, cy = y + 6.75f;
                        g.DrawLine(pen,
                            cx + (float)Math.Cos(ang) * 3.8f, cy + (float)Math.Sin(ang) * 3.8f,
                            cx + (float)Math.Cos(ang) * 5.8f, cy + (float)Math.Sin(ang) * 5.8f);
                    }
                    break;
                case ButtonIcon.Clock:
                    g.DrawEllipse(pen, x + 1.8f, y + 1.8f, 10f, 10f);
                    g.DrawLine(pen, x + 6.8f, y + 3.8f, x + 6.8f, y + 7.0f);
                    g.DrawLine(pen, x + 6.8f, y + 7.0f, x + 9.2f, y + 8.2f);
                    break;
            }
        }
    }
}

class RoundedCard : Panel
{
    Color? customFill;
    Color? customBorder;
    int cornerRadius = 12;

    public Color FillColor { get { return customFill ?? Theme.BgCard; } set { customFill = value; Invalidate(); } }
    public Color BorderColor { get { return customBorder ?? Theme.BorderSubtle; } set { customBorder = value; Invalidate(); } }
    public void ResetColors() { customFill = null; customBorder = null; Invalidate(); }
    public int CornerRadius { get { return cornerRadius; } set { cornerRadius = value; Invalidate(); } }

    public RoundedCard()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Theme.FillRounded(g, rect, cornerRadius, customFill ?? Theme.BgCard);
        Theme.DrawRounded(g, rect, cornerRadius, customBorder ?? Theme.BorderSubtle, 1f);
    }
}

class ModernTextBox : Control
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    const int EM_SETCUEBANNER = 0x1501;

    public readonly TextBox Inner = new TextBox();
    bool focused;
    int cornerRadius = 8;
    string placeholder = "";

    public override string Text { get { return Inner.Text; } set { Inner.Text = value; } }
    public int MaxLength { get { return Inner.MaxLength; } set { Inner.MaxLength = value; } }
    public Font InputFont { get { return Inner.Font; } set { Inner.Font = value; PositionInner(); } }
    public bool ReadOnly { get { return Inner.ReadOnly; } set { Inner.ReadOnly = value; Invalidate(); } }
    public string Placeholder
    {
        get { return placeholder; }
        set { placeholder = value ?? ""; ApplyPlaceholder(); }
    }

    public ModernTextBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 34;
        Cursor = Cursors.IBeam;

        Inner.BorderStyle = BorderStyle.None;
        Inner.Font = Theme.FontUI(9.25f, FontStyle.Regular);
        Inner.GotFocus += delegate { focused = true; SyncInnerColors(); Invalidate(); };
        Inner.LostFocus += delegate { focused = false; SyncInnerColors(); Invalidate(); };
        Inner.TextChanged += delegate { OnTextChanged(EventArgs.Empty); };
        Inner.KeyDown += (s, e) => OnKeyDown(e);
        Inner.HandleCreated += delegate { ApplyPlaceholder(); };
        Controls.Add(Inner);
        SyncInnerColors();
        PositionInner();
        Theme.ThemeChanged += delegate { if (!IsDisposed) { SyncInnerColors(); Invalidate(); } };
    }

    void ApplyPlaceholder()
    {
        if (Inner.IsHandleCreated && placeholder.Length > 0)
            SendMessage(Inner.Handle, EM_SETCUEBANNER, new IntPtr(1), placeholder);
    }

    void SyncInnerColors()
    {
        Inner.BackColor = !Enabled ? Theme.BgInputDis : focused ? Theme.BgInputFocus : Theme.BgInput;
        Inner.ForeColor = Enabled ? Theme.TextPrimary : Theme.TextSecondary;
    }

    void PositionInner()
    {
        int padX = 11;
        int innerH = Inner.PreferredHeight;
        Inner.Location = new Point(padX, Math.Max(4, (Height - innerH) / 2));
        Inner.Width = Math.Max(10, Width - padX * 2);
    }

    protected override void OnResize(EventArgs e) { PositionInner(); base.OnResize(e); }
    protected override void OnEnabledChanged(EventArgs e) { Inner.Enabled = Enabled; SyncInnerColors(); Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnClick(EventArgs e) { if (Enabled) Inner.Focus(); base.OnClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        Color fill = !Enabled ? Theme.BgInputDis : focused ? Theme.BgInputFocus : Theme.BgInput;
        Color border = !Enabled ? Theme.BorderSubtle : focused ? Theme.BorderFocus : Theme.BorderInput;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Theme.FillRounded(g, rect, cornerRadius, fill);
        Theme.DrawRounded(g, rect, cornerRadius, border, focused && Enabled ? 1.4f : 1f);
    }
}

class StatusPill : Control
{
    Color dotColor;
    Color bgColor;
    Color textColor;
    string label = "Offline";
    bool pulsing;
    float pulsePhase;

    public StatusPill()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.FontUI(8f, FontStyle.Bold);
        Size = new Size(92, 24);
        dotColor = Theme.TextMuted;
        bgColor = Theme.BgElevated;
        textColor = Theme.TextSecondary;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void TickPulse()
    {
        if (!pulsing) return;
        pulsePhase += 0.14f;
        if (pulsePhase > (float)(Math.PI * 2.0)) pulsePhase = 0f;
        Invalidate();
    }

    public void SetState(string text, Color dot, Color bg, Color fg, bool livePulse)
    {
        pulsing = livePulse;
        if (label == text && dotColor == dot && bgColor == bg && textColor == fg) return;
        label = text;
        dotColor = dot;
        bgColor = bg;
        textColor = fg;
        Size textSz = TextRenderer.MeasureText(label, Font, new Size(400, 30), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        int desired = Math.Max(66, textSz.Width + 28);
        if (Width != desired) Width = desired;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Theme.FillRounded(g, rect, Height / 2f, bgColor);
        Theme.DrawRounded(g, rect, Height / 2f, Color.FromArgb(70, dotColor), 1f);

        float cx = 13f, cy = Height / 2f;
        if (pulsing)
        {
            float s = (float)(Math.Sin(pulsePhase) * 0.5 + 0.5);
            float rr = 3.5f + s * 3.5f;
            int alpha = (int)((1f - s) * 110);
            using (var ring = new SolidBrush(Color.FromArgb(alpha, dotColor)))
                g.FillEllipse(ring, cx - rr, cy - rr, rr * 2f, rr * 2f);
        }
        using (var b = new SolidBrush(dotColor))
            g.FillEllipse(b, cx - 3f, cy - 3f, 6f, 6f);

        var textRect = new Rectangle(21, 0, Width - 25, Height);
        TextRenderer.DrawText(g, label, Font, textRect, textColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}

class SegmentedTabs : Control
{
    readonly string[] labels;
    int selectedIndex;
    int hoverIndex = -1;
    readonly bool[] badges;
    public event Action<int> SelectedChanged = delegate { };

    public int SelectedIndex
    {
        get { return selectedIndex; }
        set
        {
            if (value < 0 || value >= labels.Length || selectedIndex == value) return;
            selectedIndex = value;
            badges[value] = false;
            Invalidate();
            SelectedChanged(selectedIndex);
        }
    }

    public SegmentedTabs(params string[] items)
    {
        labels = items;
        badges = new bool[items.Length];
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.FontUI(8.5f, FontStyle.Bold);
        Height = 32;
        Cursor = Cursors.Hand;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void SetBadge(int index, bool show)
    {
        if (index < 0 || index >= badges.Length || badges[index] == show) return;
        badges[index] = show;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int w = Math.Max(1, Width - 6);
        int idx = (int)((e.X - 3) / (w / (float)labels.Length));
        if (idx < 0 || idx >= labels.Length) idx = -1;
        if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            int w = Math.Max(1, Width - 6);
            int idx = (int)((e.X - 3) / (w / (float)labels.Length));
            if (idx >= 0 && idx < labels.Length) SelectedIndex = idx;
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 9f, Theme.BgInput);
        Theme.DrawRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 9f, Theme.BorderSubtle, 1f);

        float segW = (Width - 6f) / labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            var r = new RectangleF(3f + i * segW, 3f, segW, Height - 6f);
            bool sel = i == selectedIndex;
            if (sel)
            {
                Theme.FillRounded(g, r, 6.5f, Theme.BgElevated);
                Theme.DrawRounded(g, r, 6.5f, Color.FromArgb(90, Theme.Accent), 1f);
            }
            else if (i == hoverIndex)
                Theme.FillRounded(g, r, 6.5f, Theme.BgCardHover);

            Color fg = sel ? Theme.TextPrimary : i == hoverIndex ? Theme.TextSecondary : Theme.TextMuted;
            TextRenderer.DrawText(g, labels[i], Font, Rectangle.Round(r), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (badges[i] && !sel)
            {
                using (var b = new SolidBrush(Theme.Accent))
                    g.FillEllipse(b, r.Right - 13f, r.Top + 5f, 6f, 6f);
            }
        }
    }
}

class SeekProgressBar : Control
{
    double duration, position;
    bool interactive, hovering, dragging;
    int hoverX;
    public event Action<double> SeekRequested = delegate { };

    public double Duration { get { return duration; } set { duration = Math.Max(0, value); Invalidate(); } }
    public double Position { get { return position; } set { if (!dragging) { position = Math.Max(0, value); Invalidate(); } } }
    public bool Interactive { get { return interactive; } set { interactive = value; Cursor = value ? Cursors.Hand : Cursors.Default; Invalidate(); } }

    public SeekProgressBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 20;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    double XToSeconds(int x)
    {
        float pad = 6f;
        float trackW = Math.Max(1f, Width - pad * 2f);
        double frac = (x - pad) / trackW;
        if (frac < 0) frac = 0;
        if (frac > 1) frac = 1;
        return frac * duration;
    }

    protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        hoverX = e.X;
        if (dragging && interactive && duration > 0) { position = XToSeconds(e.X); Invalidate(); }
        else if (hovering && interactive) Invalidate();
        base.OnMouseMove(e);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && interactive && duration > 0)
        {
            dragging = true; Capture = true; position = XToSeconds(e.X); Invalidate();
        }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (dragging)
        {
            dragging = false; Capture = false;
            if (interactive && duration > 0) { double t = XToSeconds(e.X); position = t; SeekRequested(t); }
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        float pad = 6f;
        float trackW = Math.Max(1f, Width - pad * 2f);
        float trackH = (hovering || dragging) && interactive ? 6f : 4.5f;
        float trackY = (Height - trackH) / 2f;

        Color trackBg = Theme.IsDark ? Color.FromArgb(42, 46, 56) : Color.FromArgb(220, 224, 232);
        Theme.FillRounded(g, new RectangleF(pad, trackY, trackW, trackH), trackH / 2f, trackBg);

        double frac = duration > 0 ? Math.Min(1.0, Math.Max(0.0, position / duration)) : 0.0;
        float fillW = (float)(trackW * frac);
        if (fillW > 1f)
        {
            using (var path = Theme.RoundedRect(new RectangleF(pad, trackY, fillW, trackH), trackH / 2f))
            using (var grad = new LinearGradientBrush(
                new RectangleF(pad, trackY, Math.Max(4f, fillW), trackH),
                Theme.AccentPressed, Theme.AccentHover, 0f))
                g.FillPath(grad, path);
        }

        if (interactive && duration > 0 && (hovering || dragging))
        {
            float hx = Math.Max(pad, Math.Min(Width - pad, hoverX));
            if (hx > pad + fillW && hovering && !dragging)
                Theme.FillRounded(g, new RectangleF(pad + fillW, trackY, hx - (pad + fillW), trackH),
                    trackH / 2f, Color.FromArgb(48, Theme.Accent));

            float knobR = dragging ? 6.5f : 5.5f;
            float kx = pad + fillW;
            using (var halo = new SolidBrush(Color.FromArgb(60, Theme.Accent)))
                g.FillEllipse(halo, kx - knobR - 3f, Height / 2f - knobR - 3f, (knobR + 3f) * 2f, (knobR + 3f) * 2f);
            using (var b = new SolidBrush(Theme.IsDark ? Color.White : Theme.Accent))
                g.FillEllipse(b, kx - knobR, Height / 2f - knobR, knobR * 2f, knobR * 2f);

            // Inline hover timestamp pill
            string ts = Party.FormatTime(XToSeconds((int)hx));
            using (var f = Theme.FontMono(7.25f, FontStyle.Bold))
            {
                Size sz = TextRenderer.MeasureText(ts, f, new Size(60, 16), TextFormatFlags.NoPadding);
                float px = Math.Max(2f, Math.Min(Width - sz.Width - 10f, hx - (sz.Width + 8f) / 2f));
                if (Height >= 22)
                {
                    var tipRect = new RectangleF(px, 0f, sz.Width + 8f, 13f);
                    Theme.FillRounded(g, tipRect, 4f, Theme.BgElevated);
                    Theme.DrawRounded(g, tipRect, 4f, Theme.BorderInput, 1f);
                    TextRenderer.DrawText(g, ts, f, Rectangle.Round(tipRect), Theme.TextPrimary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }
    }
}

class DriftMeter : Control
{
    double driftMs;
    bool active;

    public DriftMeter()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 16;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void UpdateDrift(double ms, bool isActive)
    {
        if (Math.Abs(driftMs - ms) < 1 && active == isActive) return;
        driftMs = ms;
        active = isActive;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        float barW = Math.Max(20f, Width - 58f);
        float barY = (Height - 4f) / 2f;
        Theme.FillRounded(g, new RectangleF(0f, barY, barW, 4f), 2f, Theme.BgInput);
        float mid = barW / 2f;
        using (var midPen = new Pen(Theme.BorderInput, 1f))
            g.DrawLine(midPen, mid, barY - 2f, mid, barY + 6f);

        Color statusColor = Theme.TextMuted;
        string text = "-- ms";
        if (active)
        {
            double clamped = Math.Max(-1000, Math.Min(1000, driftMs));
            float offset = (float)(clamped / 1000.0) * (mid - 3f);
            statusColor = Math.Abs(driftMs) < 150 ? Theme.Success : Math.Abs(driftMs) < 800 ? Theme.Warning : Theme.Danger;
            using (var b = new SolidBrush(statusColor))
                g.FillEllipse(b, mid + offset - 3.2f, barY - 1.2f, 6.4f, 6.4f);
            string sign = driftMs >= 5 ? "+" : "";
            text = sign + Math.Round(driftMs) + " ms";
        }
        using (var f = Theme.FontMono(7.25f, FontStyle.Regular))
            TextRenderer.DrawText(g, text, f, new Rectangle((int)barW + 4, 0, 54, Height), statusColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

class RttSparkline : Control
{
    readonly List<double> samples = new List<double>();

    public RttSparkline()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 68;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void SetSamples(List<double> data)
    {
        samples.Clear();
        if (data != null) samples.AddRange(data);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        var box = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Theme.FillRounded(g, box, 8f, Theme.BgInput);
        Theme.DrawRounded(g, box, 8f, Theme.BorderSubtle, 1f);

        using (var lblFont = Theme.FontUI(7f, FontStyle.Bold))
        using (var valFont = Theme.FontMono(7.25f, FontStyle.Regular))
        {
            TextRenderer.DrawText(g, "LATENCY SPARKLINE", lblFont, new Rectangle(10, 6, 130, 14), Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);

            if (samples.Count < 2)
            {
                TextRenderer.DrawText(g, "Waiting for ping samples…", valFont,
                    new Rectangle(10, 24, Width - 20, Height - 30), Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }

            double min = double.MaxValue, max = 0, sum = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                double v = samples[i];
                if (v < min) min = v;
                if (v > max) max = v;
                sum += v;
            }
            double avg = sum / samples.Count;
            string stats = string.Format("min {0} · avg {1} · max {2} ms", Math.Round(min), Math.Round(avg), Math.Round(max));
            TextRenderer.DrawText(g, stats, valFont, new Rectangle(Width - 200, 5, 190, 14), Theme.TextSecondary,
                TextFormatFlags.Right | TextFormatFlags.NoPadding);

            float padX = 10f, topY = 24f, botY = Height - 8f;
            float plotW = Math.Max(1f, Width - padX * 2f);
            float plotH = Math.Max(6f, botY - topY);
            double scaleMax = Math.Max(20.0, max * 1.15);

            var pts = new PointF[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                float px = padX + (samples.Count == 1 ? plotW : plotW * i / (samples.Count - 1));
                float py = botY - (float)(Math.Min(scaleMax, samples[i]) / scaleMax) * plotH;
                pts[i] = new PointF(px, py);
            }

            using (var area = new GraphicsPath())
            {
                area.AddLine(pts[0].X, botY, pts[0].X, pts[0].Y);
                area.AddLines(pts);
                area.AddLine(pts[pts.Length - 1].X, pts[pts.Length - 1].Y, pts[pts.Length - 1].X, botY);
                area.CloseFigure();
                using (var fill = new LinearGradientBrush(new RectangleF(0, topY, 10, plotH + 2),
                    Color.FromArgb(65, Theme.Success), Color.FromArgb(6, Theme.Success), 90f))
                    g.FillPath(fill, area);
            }
            using (var linePen = new Pen(Theme.Success, 1.6f))
            {
                linePen.LineJoin = LineJoin.Round;
                g.DrawLines(linePen, pts);
            }
            var last = pts[pts.Length - 1];
            using (var b = new SolidBrush(Theme.Success))
                g.FillEllipse(b, last.X - 3f, last.Y - 3f, 6f, 6f);
        }
    }
}

class MemberEntry
{
    public string Name;
    public bool IsSelf;
    public double? Duration;
    public double? SelfDuration;
    public bool LengthMismatch;
    public bool? Ready;
}

class MemberListView : Control
{
    readonly List<MemberEntry> entries = new List<MemberEntry>();
    string emptyText = "Friends who join with your party code will appear here.";
    int scrollY, hoverIndex = -1;
    const int RowHeight = 48;
    public string EmptyText { get { return emptyText; } set { emptyText = value; Invalidate(); } }

    public MemberListView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        AccessibleName = "People in the party";
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void SetEntries(List<MemberEntry> items)
    {
        entries.Clear();
        if (items != null) entries.AddRange(items);
        ClampScroll();
        Invalidate();
    }

    void ClampScroll()
    {
        int max = Math.Max(0, entries.Count * RowHeight - Height);
        if (scrollY > max) scrollY = max;
        if (scrollY < 0) scrollY = 0;
    }

    protected override void OnResize(EventArgs e) { ClampScroll(); base.OnResize(e); }
    protected override void OnMouseWheel(MouseEventArgs e) { scrollY -= e.Delta / 4; ClampScroll(); Invalidate(); base.OnMouseWheel(e); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int idx = entries.Count == 0 ? -1 : (e.Y + scrollY) / RowHeight;
        if (idx < 0 || idx >= entries.Count) idx = -1;
        if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { if (hoverIndex != -1) { hoverIndex = -1; Invalidate(); } base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);

        if (entries.Count == 0)
        {
            using (var f = Theme.FontUI(8.75f, FontStyle.Regular))
                TextRenderer.DrawText(g, emptyText, f, new Rectangle(16, 0, Math.Max(10, Width - 32), Height),
                    Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return;
        }

        bool overflow = entries.Count * RowHeight > Height;
        using (var nameFont = Theme.FontUI(9.25f, FontStyle.Bold))
        using (var subFont = Theme.FontUI(7.85f, FontStyle.Regular))
        using (var badgeFont = Theme.FontUI(6.85f, FontStyle.Bold))
        using (var initFont = Theme.FontUI(9f, FontStyle.Bold))
        {
            for (int i = 0; i < entries.Count; i++)
            {
                int y = i * RowHeight - scrollY;
                if (y + RowHeight < 0 || y > Height) continue;

                var item = entries[i];
                if (i == hoverIndex)
                    Theme.FillRounded(g, new RectangleF(2f, y + 2f, Width - 4f, RowHeight - 4f), 8f, Theme.BgCardHover);

                Color av = Theme.AvatarColor(item.Name);
                var avRect = new RectangleF(10f, y + (RowHeight - 30f) / 2f, 30f, 30f);
                using (var ab = new SolidBrush(Color.FromArgb(46, av))) g.FillEllipse(ab, avRect);
                using (var ap = new Pen(Color.FromArgb(145, av), 1.1f)) g.DrawEllipse(ap, avRect);

                string initial = string.IsNullOrEmpty(item.Name) ? "?" : item.Name.Substring(0, 1).ToUpperInvariant();
                TextRenderer.DrawText(g, initial, initFont, Rectangle.Round(avRect),
                    Theme.IsDark ? Color.FromArgb(Math.Min(255, av.R + 40), Math.Min(255, av.G + 40), Math.Min(255, av.B + 40)) : av,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                int textX = 49;
                int rightReserve = overflow ? 84 : 76;
                Size nameSz = TextRenderer.MeasureText(item.Name, nameFont, new Size(Math.Max(40, Width - textX - rightReserve), 20), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int maxNameW = Math.Max(40, Width - textX - rightReserve - (item.IsSelf ? 38 : 0));
                var nameRect = new Rectangle(textX, y + 8, Math.Min(nameSz.Width + 2, maxNameW), 18);
                TextRenderer.DrawText(g, item.Name, nameFont, nameRect, Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                if (item.IsSelf)
                {
                    var badgeRect = new RectangleF(nameRect.Right + 6, y + 10, 31, 14);
                    Theme.FillRounded(g, badgeRect, 4f, Theme.AccentSoft);
                    TextRenderer.DrawText(g, "YOU", badgeFont, Rectangle.Round(badgeRect), Theme.IsDark ? Theme.AccentHover : Theme.AccentPressed,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }

                string sub;
                Color subColor;
                if (item.Duration == null) { sub = "No video open"; subColor = Theme.TextMuted; }
                else if (item.LengthMismatch && item.SelfDuration.HasValue)
                {
                    double delta = Math.Abs(item.Duration.Value - item.SelfDuration.Value);
                    sub = Party.FormatTime(item.Duration.Value) + " · Length diff ±" + Party.FormatTime(delta);
                    subColor = Theme.Warning;
                }
                else { sub = Party.FormatTime(item.Duration.Value) + " · Matched"; subColor = Theme.TextSecondary; }

                TextRenderer.DrawText(g, sub, subFont, new Rectangle(textX, y + 25, Math.Max(40, Width - textX - rightReserve), 16),
                    subColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                // Ready pill on right
                string pillText;
                Color pillColor, pillBg;
                if (item.Ready == true) { pillText = "READY"; pillColor = Theme.Success; pillBg = Theme.SuccessSoft; }
                else if (item.Ready == false) { pillText = "WAIT"; pillColor = Theme.Warning; pillBg = Theme.WarningSoft; }
                else if (item.Duration != null && !item.LengthMismatch) { pillText = "SYNC"; pillColor = Theme.Success; pillBg = Theme.SuccessSoft; }
                else if (item.LengthMismatch) { pillText = "DIFF"; pillColor = Theme.Warning; pillBg = Theme.WarningSoft; }
                else { pillText = "IDLE"; pillColor = Theme.TextMuted; pillBg = Theme.BgInput; }

                int px = Width - (overflow ? 62 : 54);
                var pillRect = new RectangleF(px, y + (RowHeight - 18f) / 2f, 46f, 18f);
                Theme.FillRounded(g, pillRect, 9f, pillBg);
                Theme.DrawRounded(g, pillRect, 9f, Color.FromArgb(65, pillColor), 1f);
                TextRenderer.DrawText(g, pillText, badgeFont, Rectangle.Round(pillRect), pillColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            DrawScrollbar(g, entries.Count * RowHeight, Height, scrollY, Width);
        }
    }

    public static void DrawScrollbar(Graphics g, int contentH, int viewH, int scrollY, int width)
    {
        if (contentH <= viewH || viewH <= 24) return;
        float trackH = viewH - 8f;
        float thumbH = Math.Max(22f, trackH * ((float)viewH / contentH));
        float maxScroll = Math.Max(1f, contentH - viewH);
        float thumbY = 4f + (trackH - thumbH) * (scrollY / maxScroll);
        Theme.FillRounded(g, new RectangleF(width - 6f, thumbY, 4f, thumbH), 2f, Color.FromArgb(95, 130, 140, 160));
    }
}

class ChatMessage
{
    public string Sender;
    public string Text;
    public string Time;
    public bool IsSelf;
    public bool IsSystem;
}

class ChatFeedView : Control
{
    readonly List<ChatMessage> messages = new List<ChatMessage>();
    int scrollY;
    const int BubblePadY = 6;

    public ChatFeedView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void Add(ChatMessage msg)
    {
        messages.Add(msg);
        if (messages.Count > 200) messages.RemoveAt(0);
        ScrollToBottom();
        Invalidate();
    }

    public void Clear() { messages.Clear(); scrollY = 0; Invalidate(); }

    int TotalHeight()
    {
        int total = 6;
        using (var bodyFont = Theme.FontUI(8.75f, FontStyle.Regular))
        {
            for (int i = 0; i < messages.Count; i++)
                total += MeasureMessageHeight(messages[i], bodyFont) + 6;
        }
        return total;
    }

    int MeasureMessageHeight(ChatMessage m, Font bodyFont)
    {
        if (m.IsSystem) return 22;
        int maxW = Math.Max(100, Width - 64);
        Size sz = TextRenderer.MeasureText(m.Text, bodyFont, new Size(maxW, 400),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        return Math.Max(22, sz.Height) + (m.IsSelf ? 12 : 24);
    }

    public void ScrollToBottom()
    {
        int total = TotalHeight();
        scrollY = Math.Max(0, total - Height);
    }

    protected override void OnResize(EventArgs e) { ScrollToBottom(); base.OnResize(e); }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int max = Math.Max(0, TotalHeight() - Height);
        scrollY = Math.Max(0, Math.Min(max, scrollY - e.Delta / 4));
        Invalidate();
        base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);

        if (messages.Count == 0)
        {
            using (var f = Theme.FontUI(8.5f, FontStyle.Regular))
                TextRenderer.DrawText(g, "Room chat is live via Syncplay.\nSay hi or use a quick reaction below!", f,
                    new Rectangle(16, 0, Math.Max(10, Width - 32), Height), Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            return;
        }

        int total = TotalHeight();
        int y = 6 - scrollY;
        using (var bodyFont = Theme.FontUI(8.75f, FontStyle.Regular))
        using (var metaFont = Theme.FontUI(7.25f, FontStyle.Bold))
        using (var timeFont = Theme.FontMono(6.8f, FontStyle.Regular))
        {
            for (int i = 0; i < messages.Count; i++)
            {
                var m = messages[i];
                int h = MeasureMessageHeight(m, bodyFont);
                if (y + h >= 0 && y <= Height)
                {
                    if (m.IsSystem)
                    {
                        var r = new Rectangle(12, y, Width - 24, h);
                        TextRenderer.DrawText(g, m.Text, timeFont, r, Theme.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                    else
                    {
                        int maxW = Math.Max(80, Width - 64);
                        Size sz = TextRenderer.MeasureText(m.Text, bodyFont, new Size(maxW, 400),
                            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                        int bw = Math.Max(56, Math.Min(maxW + 18, sz.Width + 20));
                        int bh = Math.Max(22, sz.Height + 10);

                        if (m.IsSelf)
                        {
                            int bx = Width - bw - 12;
                            var br = new RectangleF(bx, y + 2, bw, bh);
                            Theme.FillRounded(g, br, 9f, Theme.AccentSoft);
                            Theme.DrawRounded(g, br, 9f, Color.FromArgb(80, Theme.Accent), 1f);
                            TextRenderer.DrawText(g, m.Text, bodyFont, new Rectangle(bx + 10, y + BubblePadY, bw - 20, bh - 8),
                                Theme.TextPrimary, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                        }
                        else
                        {
                            Color av = Theme.AvatarColor(m.Sender);
                            TextRenderer.DrawText(g, m.Sender, metaFont, new Rectangle(12, y, 160, 14), av,
                                TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                            TextRenderer.DrawText(g, m.Time, timeFont, new Rectangle(Width - 64, y, 52, 14), Theme.TextMuted,
                                TextFormatFlags.Right | TextFormatFlags.NoPadding);
                            var br = new RectangleF(10, y + 14, bw, bh);
                            Theme.FillRounded(g, br, 9f, Theme.BgElevated);
                            Theme.DrawRounded(g, br, 9f, Theme.BorderSubtle, 1f);
                            TextRenderer.DrawText(g, m.Text, bodyFont, new Rectangle(20, y + 19, bw - 20, bh - 8),
                                Theme.TextPrimary, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                        }
                    }
                }
                y += h + 6;
            }
            MemberListView.DrawScrollbar(g, total, Height, scrollY, Width);
        }
    }
}

class ActivityItem { public string Time; public string Kind; public string Text; }

class ActivityLogView : Control
{
    readonly List<ActivityItem> items = new List<ActivityItem>();
    int scrollY;
    const int RowH = 26;

    public ActivityLogView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void Add(string kind, string text)
    {
        items.Insert(0, new ActivityItem { Time = DateTime.Now.ToString("HH:mm:ss"), Kind = kind, Text = text });
        if (items.Count > 150) items.RemoveAt(items.Count - 1);
        Invalidate();
    }

    public void Clear() { items.Clear(); scrollY = 0; Invalidate(); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int max = Math.Max(0, items.Count * RowH - Height);
        scrollY = Math.Max(0, Math.Min(max, scrollY - e.Delta / 4));
        Invalidate();
        base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        if (items.Count == 0)
        {
            using (var f = Theme.FontUI(8.5f, FontStyle.Regular))
                TextRenderer.DrawText(g, "No events yet. Joins, seeks, pauses and sync actions appear here.", f,
                    new Rectangle(16, 0, Math.Max(10, Width - 32), Height), Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        using (var tFont = Theme.FontMono(7.25f, FontStyle.Regular))
        using (var bFont = Theme.FontUI(8.25f, FontStyle.Regular))
        {
            for (int i = 0; i < items.Count; i++)
            {
                int y = i * RowH - scrollY;
                if (y + RowH < 0 || y > Height) continue;
                var it = items[i];
                Color dot = Theme.TextMuted;
                if (it.Kind == "join" || it.Kind == "play" || it.Kind == "sync") dot = Theme.Success;
                else if (it.Kind == "leave" || it.Kind == "error") dot = Theme.Danger;
                else if (it.Kind == "pause" || it.Kind == "warn") dot = Theme.Warning;
                else if (it.Kind == "seek" || it.Kind == "file") dot = Theme.Accent;

                using (var db = new SolidBrush(dot))
                    g.FillEllipse(db, 8f, y + (RowH - 6f) / 2f, 6f, 6f);
                TextRenderer.DrawText(g, it.Time, tFont, new Rectangle(20, y, 56, RowH), Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, it.Text, bFont, new Rectangle(78, y, Math.Max(20, Width - 90), RowH), Theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            MemberListView.DrawScrollbar(g, items.Count * RowH, Height, scrollY, Width);
        }
    }
}

class RecentFilesView : Control
{
    readonly List<string> paths = new List<string>();
    int hoverIndex = -1, scrollY;
    const int RowH = 38;
    public event Action<string> FileClicked = delegate { };

    public RecentFilesView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void SetFiles(List<string> list)
    {
        paths.Clear();
        if (list != null) paths.AddRange(list);
        scrollY = 0;
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int max = Math.Max(0, paths.Count * RowH - Height);
        scrollY = Math.Max(0, Math.Min(max, scrollY - e.Delta / 4));
        Invalidate();
        base.OnMouseWheel(e);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int idx = paths.Count == 0 ? -1 : (e.Y + scrollY) / RowH;
        if (idx < 0 || idx >= paths.Count) idx = -1;
        if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && hoverIndex >= 0 && hoverIndex < paths.Count)
            FileClicked(paths[hoverIndex]);
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        if (paths.Count == 0)
        {
            using (var f = Theme.FontUI(8.25f, FontStyle.Regular))
                TextRenderer.DrawText(g, "Videos you open appear here for quick replay.\nStored strictly locally — never shared.", f,
                    new Rectangle(12, 0, Math.Max(10, Width - 24), Height), Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        using (var nameFont = Theme.FontUI(8.5f, FontStyle.Bold))
        using (var dirFont = Theme.FontMono(7f, FontStyle.Regular))
        {
            for (int i = 0; i < paths.Count; i++)
            {
                int y = i * RowH - scrollY;
                if (y + RowH < 0 || y > Height) continue;
                if (i == hoverIndex)
                    Theme.FillRounded(g, new RectangleF(2, y + 2, Width - 4, RowH - 4), 7f, Theme.BgCardHover);
                string p = paths[i];
                string fn = p;
                string dir = "";
                try { fn = System.IO.Path.GetFileName(p); dir = System.IO.Path.GetDirectoryName(p) ?? ""; } catch { }
                ModernButton.DrawIcon(g, ButtonIcon.Open, new RectangleF(10, y + 12, 13, 13), Theme.Accent);
                TextRenderer.DrawText(g, fn, nameFont, new Rectangle(30, y + 4, Math.Max(20, Width - 42), 16),
                    Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, dir, dirFont, new Rectangle(30, y + 20, Math.Max(20, Width - 42), 14),
                    Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            MemberListView.DrawScrollbar(g, paths.Count * RowH, Height, scrollY, Width);
        }
    }
}

class CountBadge : Control
{
    string count = "0";
    public override string Text { get { return count; } set { count = value ?? "0"; Invalidate(); } }

    public CountBadge()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.FontUI(7.25f, FontStyle.Bold);
        Size = new Size(36, 18);
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        Theme.FillRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Height / 2f, Theme.BgElevated);
        Theme.DrawRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Height / 2f, Theme.BorderSubtle, 1f);
        TextRenderer.DrawText(g, count, Font, new Rectangle(0, 0, Width, Height), Theme.TextSecondary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }
}

class ToggleSwitch : Control
{
    bool isChecked, hovered;
    public bool Checked
    {
        get { return isChecked; }
        set { if (isChecked != value) { isChecked = value; Invalidate(); CheckedChanged(this, EventArgs.Empty); } }
    }
    public event EventHandler CheckedChanged = delegate { };

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.FontUI(8.75f, FontStyle.Regular);
        Cursor = Cursors.Hand;
        Height = 24;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Math.Max(10, Width - 42), Height),
            hovered ? Theme.TextPrimary : Theme.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

        float tw = 34f, th = 18f;
        float tx = Width - tw - 1f, ty = (Height - th) / 2f;
        var pill = new RectangleF(tx, ty, tw, th);
        Theme.FillRounded(g, pill, th / 2f, isChecked ? Theme.Accent : Theme.BgInput);
        Theme.DrawRounded(g, pill, th / 2f, isChecked ? Theme.Accent : Theme.BorderInput, 1f);
        float kd = 12f;
        float kx = isChecked ? tx + tw - kd - 3f : tx + 3f;
        using (var b = new SolidBrush(isChecked ? Theme.AccentText : Theme.TextSecondary))
            g.FillEllipse(b, kx, ty + (th - kd) / 2f, kd, kd);
    }
}

class ToastBanner : Control
{
    string message = "";
    Color accentColor;
    public ToastBanner()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Visible = false;
        Cursor = Cursors.Hand;
        accentColor = Theme.Accent;
        Theme.ThemeChanged += delegate { if (!IsDisposed) Invalidate(); };
    }

    public void ShowMessage(string text, Color accent)
    {
        message = text;
        accentColor = accent;
        Visible = true;
        BringToFront();
        Invalidate();
    }

    protected override void OnClick(EventArgs e) { Visible = false; base.OnClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        Theme.FillRounded(g, r, 9f, Theme.BgElevated);
        Theme.DrawRounded(g, r, 9f, Color.FromArgb(120, accentColor), 1.1f);
        Theme.FillRounded(g, new RectangleF(6f, 8f, 3.5f, Height - 16f), 2f, accentColor);
        using (var f = Theme.FontUI(8.4f, FontStyle.Bold))
            TextRenderer.DrawText(g, message, f, new Rectangle(16, 0, Math.Max(10, Width - 26), Height),
                Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }
}
