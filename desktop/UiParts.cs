using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace LaundrifyDesktop;

/// <summary>
/// Badge status berbentuk pil (seperti .badge di web) — SATU rutinitas gambar untuk semua status, jadi ukurannya sama di mana pun.
/// Pil selalu lebih besar dari teks: padding 14 px kiri-kanan, 5 px atas-bawah, tinggi minimum 26 px, sudut penuh (radius = setengah tinggi), anti-alias.
/// </summary>
public static class Badge
{
    private const int PadX = 14, PadY = 5, MinHeight = 26;

    /// <summary>Font badge: sedang (medium) ~10.5 pt; Segoe UI Semibold bila tersedia.</summary>
    public static Font CreateFont() => Theme.FontName == "Segoe UI"
        ? new Font("Segoe UI Semibold", 10.5f)
        : new Font(Theme.FontName, 10.5f, FontStyle.Bold);

    public static Size Measure(Control c, string text) => Measure(c.DeviceDpi, text);

    public static Size Measure(int dpi, string text)
    {
        using var f = CreateFont();
        var t = TextRenderer.MeasureText(text, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return new Size(t.Width + 2 * Theme.Dp(dpi, PadX), Math.Max(Theme.Dp(dpi, MinHeight), t.Height + 2 * Theme.Dp(dpi, PadY)));
    }

    /// <summary>Gambar pil di dalam slot (rata kiri, tengah vertikal). Bila slot kurang lebar, pil menyempit dan teks dipotong dengan "…" (tidak keluar dari pil).</summary>
    public static void Draw(Graphics g, Control c, Rectangle slot, string text) => Draw(g, c.DeviceDpi, slot, text);

    public static void Draw(Graphics g, int dpi, Rectangle slot, string text)
    {
        if (text == "") return;
        var size = Measure(dpi, text);
        var rect = new Rectangle(slot.X, slot.Y + (slot.Height - size.Height) / 2, Math.Min(size.Width, slot.Width), size.Height);
        var (bg, fg) = Theme.BadgeColors(text);

        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Theme.Round(rect, rect.Height / 2))
        using (var br = new SolidBrush(bg))
            g.FillPath(br, path);
        g.SmoothingMode = smoothing;

        using var f = CreateFont();
        var textRect = Rectangle.Inflate(rect, -Theme.Dp(dpi, PadX), 0);
        TextRenderer.DrawText(g, text, f, textRect, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Panel kartu: putih, border tipis, sudut membulat (seperti .card di web).</summary>
public class RoundedPanel : Panel
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public int Radius { get; set; } = Theme.RadiusLg;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color Fill { get; set; } = Theme.White;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public Color BorderColor { get; set; } = Theme.Border;

    public RoundedPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Theme.Bg;
        Padding = new Padding(Theme.CardPadding);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), Theme.Dp(this, Radius));
        using var br = new SolidBrush(Fill);
        using var pen = new Pen(BorderColor);
        e.Graphics.FillPath(br, path);
        e.Graphics.DrawPath(pen, path);
    }
}

/// <summary>
/// Kotak input seragam (tinggi Theme.ControlHeight, border 1 px) yang memusatkan satu kontrol di dalamnya.
/// Border: abu-abu normal, biru saat fokus, merah bila Invalid.
/// </summary>
public class FieldBox : Panel
{
    private readonly Control _inner;
    private readonly Panel _surface = new() { Dock = DockStyle.Fill, BackColor = Theme.White };
    private bool _invalid;
    private bool _focused;

    public FieldBox(Control inner, int? height = null)
    {
        _inner = inner;
        Height = height ?? Theme.ControlHeight;
        Padding = new Padding(1);
        BackColor = Theme.Border;
        Margin = new Padding(0, 0, Theme.ButtonGap, 0);
        _surface.Padding = new Padding(Theme.Sm, 0, Theme.Sm, 0);
        Controls.Add(_surface);

        Theme.StyleInput(inner);
        if (inner is TextBox tb) tb.BorderStyle = BorderStyle.None; // border digambar oleh FieldBox
        if (inner is TextBox { Multiline: true })
        {
            // Teks banyak baris: isi seluruh kotak dengan jarak 8 px di atas/bawah
            _surface.Padding = new Padding(Theme.Sm, Theme.Sm, Theme.Sm, Theme.Sm);
            inner.Dock = DockStyle.Fill;
        }
        else
        {
            if (inner is TextBox t) t.BorderStyle = BorderStyle.None;
            if (inner is NumericUpDown n) n.BorderStyle = BorderStyle.None;
            inner.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            _surface.Resize += (_, _) => Center();
            inner.Resize += (_, _) => Center();
        }
        _surface.Controls.Add(inner);
        inner.Enter += (_, _) => { _focused = true; UpdateBorder(); };
        inner.Leave += (_, _) => { _focused = false; UpdateBorder(); };
        Center();
    }

    public Control Inner => _inner;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Invalid
    {
        get => _invalid;
        set { _invalid = value; UpdateBorder(); }
    }

    private void UpdateBorder() =>
        BackColor = _invalid ? Theme.Danger : _focused ? Theme.Primary : Theme.Border;

    private void Center()
    {
        if (_inner.Dock == DockStyle.Fill) return;
        var w = _surface.ClientSize.Width - _surface.Padding.Horizontal;
        if (w <= 0) return;
        _inner.Width = w;
        _inner.Left = _surface.Padding.Left;
        _inner.Top = Math.Max(0, (_surface.ClientSize.Height - _inner.Height) / 2);
    }
}

/// <summary>Ikon outline setara ikon SVG web (SidebarIcon / SummaryIcon), digambar dengan GDI+ pada kanvas 20x20.</summary>
public static class Icons
{
    public static void Draw(Graphics g, string name, Rectangle bounds, Color color)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(bounds.X, bounds.Y);
        g.ScaleTransform(bounds.Width / 20f, bounds.Height / 20f);
        using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        void Box(int x, int y, int w, int h, int r)
        {
            using var p = Theme.Round(new Rectangle(x, y, w, h), r);
            g.DrawPath(pen, p);
        }

        switch (name)
        {
            case "orders":
                Box(3, 2, 14, 16, 2);
                g.DrawLine(pen, 7, 6, 13, 6); g.DrawLine(pen, 7, 10, 13, 10); g.DrawLine(pen, 7, 14, 10, 14);
                break;
            case "customers":
                g.DrawEllipse(pen, 4f, 4f, 6f, 6f);
                g.DrawArc(pen, 2f, 12f, 10f, 10f, 180, 180);
                g.DrawEllipse(pen, 11.5f, 5.5f, 5f, 5f);
                g.DrawArc(pen, 10f, 13f, 8f, 8f, 270, 90);
                break;
            case "services":
                g.DrawPolygon(pen, new[] { new Point(3, 5), new Point(10, 2), new Point(17, 5), new Point(17, 15), new Point(10, 18), new Point(3, 15) });
                g.DrawLine(pen, 10, 8, 10, 12); g.DrawLine(pen, 8, 10, 12, 10);
                break;
            case "user-plus":
                g.DrawEllipse(pen, 3.5f, 3.5f, 7f, 7f);
                g.DrawArc(pen, 1f, 12f, 12f, 12f, 180, 180);
                g.DrawLine(pen, 16, 6, 16, 12); g.DrawLine(pen, 13, 9, 19, 9);
                break;
            case "refresh":
                g.DrawArc(pen, 3f, 3f, 14f, 14f, -30, 300);
                g.DrawLines(pen, new[] { new Point(16, 3), new Point(16, 7), new Point(12, 7) });
                break;
            case "logout":
                g.DrawLines(pen, new[] { new Point(8, 3), new Point(4, 3), new Point(4, 17), new Point(8, 17) });
                g.DrawLine(pen, 9, 10, 17, 10);
                g.DrawLines(pen, new[] { new Point(13, 6), new Point(17, 10), new Point(13, 14) });
                break;
            case "clock":
                g.DrawEllipse(pen, 2f, 2f, 16f, 16f);
                g.DrawLines(pen, new[] { new Point(10, 6), new Point(10, 10), new Point(13, 12) });
                break;
        }
        g.Restore(state);
    }

    /// <summary>Logo Laundrify (lingkaran putih dengan titik tengah) yang menyesuaikan ukuran panel.</summary>
    public static void DrawLogo(Graphics g, Size size)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var d = size.Width * 0.43f;
        using var pen = new Pen(Color.White, Math.Max(1.5f, size.Width / 20f));
        g.DrawEllipse(pen, (size.Width - d) / 2, (size.Height - d) / 2, d, d);
        var dot = size.Width * 0.09f;
        g.FillEllipse(Brushes.White, (size.Width - dot) / 2, (size.Height - dot) / 2, dot, dot);
    }
}

/// <summary>Tombol navigasi sidebar: ikon + label, aktif = biru muda (seperti .sidebar__nav-link).</summary>
public class NavButton : Control
{
    private bool _hover;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string IconName { get; set; } = "orders";
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public bool Active { get; set; }

    public NavButton()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Height = 44;
        Margin = new Padding(0, 0, 0, Theme.Xs);
        SetStyle(ControlStyles.Selectable, false);
    }

    public void SetActive(bool active) { Active = active; Invalidate(); }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (Active || _hover)
        {
            using var path = Theme.Round(rect, Theme.Dp(this, Theme.Radius));
            using var br = new SolidBrush(Active ? Theme.PrimaryLight : Theme.Bg);
            g.FillPath(br, path);
        }
        var fg = Active ? Theme.Primary : _hover ? Theme.Text : Theme.TextSecondary;
        var pad = Theme.Dp(this, Theme.Md);
        var icon = Theme.Dp(this, 20);
        Icons.Draw(g, IconName, new Rectangle(pad, (Height - icon) / 2, icon, icon), Active ? Theme.Primary : _hover ? Theme.TextSecondary : Theme.Muted);
        using var f = Theme.F(10f, Active ? FontStyle.Bold : FontStyle.Regular);
        var textLeft = pad + icon + Theme.Dp(this, Theme.Sm);
        TextRenderer.DrawText(g, Text, f, new Rectangle(textLeft, 0, Width - textLeft, Height), fg,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Profil admin di header (seperti .header__profile di web): avatar bulat biru berinisial + nama.</summary>
public class ProfileBadge : Control
{
    private bool _hover;
    private string _initials = "AD";
    private string _name = "Admin";
    private bool _showName = true;

    public ProfileBadge()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        AutoSize = true; // lebar dihitung ulang oleh layout (aman untuk DPI tinggi)
        TabStop = true;  // bisa dicapai dengan Tab; Enter / Spasi membuka menu
        SetStyle(ControlStyles.Selectable, true);
    }

    public string Initials => _initials;

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); }
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    /// <summary>Isi dari username login (mis. "admin" -> AD / Admin); tanpa username dipakai AD / Admin seperti web.</summary>
    public void SetUser(string? username)
    {
        var u = username?.Trim();
        _initials = string.IsNullOrEmpty(u) ? "AD" : u.Substring(0, Math.Min(2, u.Length)).ToUpperInvariant();
        _name = string.IsNullOrEmpty(u) ? "Admin" : char.ToUpperInvariant(u[0]) + u.Substring(1);
        RefreshLayout();
    }

    public string DisplayName => _name;

    /// <summary>Layar sempit: cukup avatar (seperti web).</summary>
    public void SetShowName(bool show)
    {
        if (_showName == show) return;
        _showName = show;
        RefreshLayout();
    }

    private void RefreshLayout() { Invalidate(); if (Parent != null) PerformLayout(); }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var h = Theme.Dp(this, 44); // area klik minimal 44 px
        if (!_showName) return new Size(h, h);
        using var f = Theme.F(9.75f, FontStyle.Bold);
        var w = Theme.Dp(this, 6 + 32 + Theme.Sm + 14) + TextRenderer.MeasureText(_name, f).Width;
        return new Size(w, h);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var d = Theme.Dp(this, 32);
        var avatar = new Rectangle(_showName ? Theme.Dp(this, 6) : (Width - d) / 2, (Height - d) / 2, d, d);
        if (_showName)
        {
            var ph = Theme.Dp(this, 44 - 8);
            var pill = new Rectangle(0, (Height - ph) / 2, Width - 1, ph - 1);
            using var path = Theme.Round(pill, ph / 2);
            if (_hover) { using var hb = new SolidBrush(Theme.Bg); g.FillPath(hb, path); }
            using var pen = new Pen(Focused ? Theme.Primary : Theme.Border);
            g.DrawPath(pen, path);
        }
        else if (_hover)
        {
            using var hb = new SolidBrush(Theme.Bg);
            g.FillEllipse(hb, avatar);
        }

        using var fill = new SolidBrush(Theme.Primary);
        g.FillEllipse(fill, avatar);
        using var initialsFont = Theme.F(9f, FontStyle.Bold);
        TextRenderer.DrawText(g, _initials, initialsFont, avatar, Theme.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (_showName)
        {
            using var nameFont = Theme.F(9.75f, FontStyle.Bold);
            var left = avatar.Right + Theme.Dp(this, Theme.Sm);
            TextRenderer.DrawText(g, _name, nameFont, new Rectangle(left, 0, Width - left, Height),
                Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }
}

public enum ToastKind { Success, Error, Info }

/// <summary>Toast global di dalam aplikasi; ditumpuk di kanan atas dan hilang otomatis. Satu instance di MainForm.</summary>
public sealed class ToastHost
{
    private readonly Form _owner;
    private readonly List<Control> _items = new();

    public ToastHost(Form owner)
    {
        _owner = owner;
        owner.Resize += (_, _) => Relayout();
    }

    public void Show(string message, ToastKind kind)
    {
        var (bg, fg, border) = kind switch
        {
            ToastKind.Success => ("#D1FAE5", "#065F46", "#A7F3D0"),
            ToastKind.Error => ("#FEE2E2", "#991B1B", "#FECACA"),
            _ => ("#DBEAFE", "#1E3A8A", "#BFDBFE"),
        };
        var icon = kind == ToastKind.Success ? "✓" : kind == ToastKind.Error ? "✕" : "ℹ";

        var pad = Theme.Dp(_owner, Theme.Md);
        var width = Math.Min(Theme.Dp(_owner, 372), _owner.ClientSize.Width - 2 * Theme.Dp(_owner, Theme.Lg));
        var label = new Label
        {
            Text = $"{icon}  {message}",
            AutoSize = true,
            MaximumSize = new Size(width - 2 * pad, 0),
            ForeColor = ColorTranslator.FromHtml(fg),
            BackColor = Color.Transparent,
            Font = Theme.F(10f, FontStyle.Bold),
            Location = new Point(pad, Theme.Dp(_owner, 12)),
        };
        var panel = new Panel { BackColor = ColorTranslator.FromHtml(bg), Width = width };
        panel.Controls.Add(label);
        panel.Height = label.PreferredHeight + 2 * Theme.Dp(_owner, 12);
        panel.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(ColorTranslator.FromHtml(border));
            using var path = Theme.Round(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), Theme.Dp(panel, Theme.Radius));
            e.Graphics.DrawPath(pen, path);
        };
        Theme.RoundCorners(panel, Theme.Radius);

        _items.Add(panel);
        _owner.Controls.Add(panel);
        panel.BringToFront();
        Relayout();

        var timer = new System.Windows.Forms.Timer { Interval = kind == ToastKind.Error ? 5000 : 3500 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            _items.Remove(panel);
            _owner.Controls.Remove(panel);
            panel.Dispose();
            Relayout();
        };
        timer.Start();
    }

    private void Relayout()
    {
        var y = Theme.Dp(_owner, Theme.HeaderHeight + Theme.Sm); // di bawah header
        foreach (var p in _items)
        {
            p.Location = new Point(_owner.ClientSize.Width - p.Width - Theme.Dp(_owner, Theme.Lg), y);
            p.BringToFront();
            y += p.Height + Theme.Dp(_owner, Theme.Sm);
        }
    }
}
