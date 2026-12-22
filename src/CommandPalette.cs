using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

class PaletteCommand
{
    public string Title;
    public string Category;
    public string Shortcut;
    public Action Run;
}

class CommandPaletteForm : Form
{
    readonly List<PaletteCommand> all;
    readonly List<PaletteCommand> filtered = new List<PaletteCommand>();
    readonly TextBox search = new TextBox();
    readonly PaletteList list = new PaletteList();
    Action pendingAction;

    public CommandPaletteForm(List<PaletteCommand> commands)
    {
        all = commands;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Size = new Size(396, 332);
        BackColor = Theme.BgCard;
        KeyPreview = true;
        DoubleBuffered = true;

        search.BorderStyle = BorderStyle.None;
        search.BackColor = Theme.BgCard;
        search.ForeColor = Theme.TextPrimary;
        search.Font = Theme.FontUI(10.25f, FontStyle.Regular);
        search.Location = new Point(40, 15);
        search.Width = Width - 96;
        search.TextChanged += delegate { ApplyFilter(); };
        search.KeyDown += HandleKey;

        list.Location = new Point(8, 52);
        list.Size = new Size(Width - 16, Height - 60);
        list.ItemChosen += delegate(PaletteCommand cmd) { RunAndClose(cmd); };

        Controls.Add(search);
        Controls.Add(list);
        ApplyFilter();

        Deactivate += delegate { if (!IsDisposed && Visible) Close(); };
        Shown += delegate { search.Focus(); };
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 14, 14));
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);

    void ApplyFilter()
    {
        string q = search.Text.Trim().ToLowerInvariant();
        filtered.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i];
            if (q.Length == 0 ||
                c.Title.ToLowerInvariant().Contains(q) ||
                c.Category.ToLowerInvariant().Contains(q))
                filtered.Add(c);
        }
        list.SetItems(filtered);
    }

    void HandleKey(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Close(); }
        else if (e.KeyCode == Keys.Down) { e.SuppressKeyPress = true; list.MoveSelection(1); }
        else if (e.KeyCode == Keys.Up) { e.SuppressKeyPress = true; list.MoveSelection(-1); }
        else if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            var sel = list.SelectedItem;
            if (sel != null) RunAndClose(sel);
        }
    }

    void RunAndClose(PaletteCommand cmd)
    {
        pendingAction = cmd.Run;
        DialogResult = DialogResult.OK;
        Close();
    }

    public void ExecutePending()
    {
        if (pendingAction != null) pendingAction();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        Theme.DrawRounded(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12f, Color.FromArgb(110, Theme.Accent), 1.3f);
        ModernButton.DrawIcon(g, ButtonIcon.Search, new RectangleF(16, 17, 15, 15), Theme.Accent);
        using (var pen = new Pen(Theme.BorderSubtle, 1f))
            g.DrawLine(pen, 0, 46, Width, 46);

        // ESC hint badge
        var escRect = new RectangleF(Width - 46, 14, 32, 20);
        Theme.FillRounded(g, escRect, 5f, Theme.BgElevated);
        Theme.DrawRounded(g, escRect, 5f, Theme.BorderInput, 1f);
        using (var f = Theme.FontMono(6.8f, FontStyle.Bold))
            TextRenderer.DrawText(g, "ESC", f, Rectangle.Round(escRect), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    class PaletteList : Control
    {
        readonly List<PaletteCommand> items = new List<PaletteCommand>();
        int selectedIndex;
        int scrollY;
        const int RowH = 36;
        public event Action<PaletteCommand> ItemChosen = delegate { };

        public PaletteCommand SelectedItem
        {
            get { return selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null; }
        }

        public PaletteList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgCard;
            Cursor = Cursors.Hand;
        }

        public void SetItems(List<PaletteCommand> list)
        {
            items.Clear();
            items.AddRange(list);
            selectedIndex = items.Count > 0 ? 0 : -1;
            scrollY = 0;
            Invalidate();
        }

        public void MoveSelection(int delta)
        {
            if (items.Count == 0) return;
            selectedIndex = (selectedIndex + delta + items.Count) % items.Count;
            int top = selectedIndex * RowH;
            if (top < scrollY) scrollY = top;
            else if (top + RowH > scrollY + Height) scrollY = top + RowH - Height;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int max = Math.Max(0, items.Count * RowH - Height);
            scrollY = Math.Max(0, Math.Min(max, scrollY - e.Delta / 3));
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = (e.Y + scrollY) / RowH;
            if (idx >= 0 && idx < items.Count && idx != selectedIndex)
            {
                selectedIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && SelectedItem != null) ItemChosen(SelectedItem);
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.SetupGraphics(g);
            g.Clear(Theme.BgCard);
            if (items.Count == 0)
            {
                using (var f = Theme.FontUI(8.75f, FontStyle.Regular))
                    TextRenderer.DrawText(g, "No matching commands", f, ClientRectangle, Theme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            using (var titleFont = Theme.FontUI(9f, FontStyle.Bold))
            using (var catFont = Theme.FontUI(7f, FontStyle.Regular))
            using (var keyFont = Theme.FontMono(7f, FontStyle.Bold))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    int y = i * RowH - scrollY;
                    if (y + RowH < 0 || y > Height) continue;
                    var cmd = items[i];
                    bool sel = i == selectedIndex;
                    if (sel)
                    {
                        Theme.FillRounded(g, new RectangleF(2, y + 2, Width - 10, RowH - 4), 8f, Theme.AccentSoft);
                        Theme.FillRounded(g, new RectangleF(2, y + 9, 3f, RowH - 18), 1.5f, Theme.Accent);
                    }
                    TextRenderer.DrawText(g, cmd.Title, titleFont, new Rectangle(14, y + 3, Width - 120, 18),
                        sel ? Theme.TextPrimary : Theme.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, cmd.Category, catFont, new Rectangle(14, y + 20, Width - 120, 13),
                        Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                    if (!string.IsNullOrEmpty(cmd.Shortcut))
                    {
                        Size sz = TextRenderer.MeasureText(cmd.Shortcut, keyFont, new Size(90, 18), TextFormatFlags.NoPadding);
                        var kr = new RectangleF(Width - sz.Width - 22, y + (RowH - 19) / 2f, sz.Width + 10, 19);
                        Theme.FillRounded(g, kr, 5f, Theme.BgElevated);
                        Theme.DrawRounded(g, kr, 5f, Theme.BorderInput, 1f);
                        TextRenderer.DrawText(g, cmd.Shortcut, keyFont, Rectangle.Round(kr), Theme.TextSecondary,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
                MemberListView.DrawScrollbar(g, items.Count * RowH, Height, scrollY, Width);
            }
        }
    }
}
