using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace LaundrifyDesktop;

/// <summary>Avatar bulat berinisial (biru primary, teks putih tebal), dipakai di kartu menu profil.</summary>
internal sealed class AvatarCircle : Control
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Initials { get; set; } = "AD";

    public AvatarCircle()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, false);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var area = new Rectangle(0, 0, Width - 1, Height - 1);
        using var br = new SolidBrush(Theme.Primary);
        g.FillEllipse(br, area);
        using var f = Theme.F(11f, FontStyle.Bold);
        TextRenderer.DrawText(g, Initials, f, area, Theme.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Baris aksi di menu: ikon + label. Hover = latar merah muda + teks merah tua (aksi berbahaya); fokus keyboard = cincin biru tipis (tanpa merah).</summary>
internal sealed class MenuActionRow : Control
{
    private bool _hover;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string IconName { get; set; } = "logout";

    public event EventHandler? Activated;

    public MenuActionRow()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Height = 44; // minimal 40 px
        TabStop = true;
        SetStyle(ControlStyles.Selectable, true);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) { e.Handled = true; Activated?.Invoke(this, EventArgs.Empty); }
    }

    protected override void OnClick(EventArgs e) { base.OnClick(e); Activated?.Invoke(this, EventArgs.Empty); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var active = _hover; // hanya hover yang memerahkan baris
        using (var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), Theme.Dp(this, Theme.Radius)))
        {
            if (active)
            {
                using var br = new SolidBrush(Theme.DangerLight);
                g.FillPath(br, path);
            }
            else if (Focused)
            {
                // fokus keyboard (Tab / baris terfokus saat menu dibuka): cincin biru, supaya Enter jelas bekerja
                using var ring = new Pen(Theme.Primary, Math.Max(1, Theme.Dp(this, 1)));
                g.DrawPath(ring, path);
            }
        }

        var pad = Theme.Dp(this, Theme.Md - 4);
        var icon = Theme.Dp(this, 20);
        var color = active ? Theme.DangerDark : Theme.TextSecondary;
        Icons.Draw(g, IconName, new Rectangle(pad, (Height - icon) / 2, icon, icon), color);

        using var f = Theme.F(10.5f, FontStyle.Bold);
        var left = pad + icon + Theme.Dp(this, Theme.Sm + 4);
        TextRenderer.DrawText(g, Text, f, new Rectangle(left, 0, Width - left, Height), active ? Theme.DangerDark : Theme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}

/// <summary>
/// Kartu dropdown profil admin: header (avatar 40 px + nama + subjudul), garis pemisah, dan baris "Keluar".
/// Putih, border tipis, sudut membulat, bayangan lembut; tertutup saat klik di luar, Esc, atau setelah memilih aksi.
/// </summary>
public sealed class ProfileMenuForm : Form
{
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
    [StructLayout(LayoutKind.Sequential)] private struct Margins { public int Left, Right, Top, Bottom; }

    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const int CsDropShadow = 0x20000;
    private const int CardRadius = 12;

    // Windows 11+: sudut membulat + bayangan asli lewat DWM. Windows 10: Region membulat + CS_DROPSHADOW.
    private static readonly bool NativeRounding = Environment.OSVersion.Version.Build >= 22000;

    private readonly MenuActionRow _logout = new() { Text = "Keluar", IconName = "logout" };

    /// <summary>Dipanggil setelah menu tertutup ketika "Keluar" dipilih.</summary>
    public event Action? LogoutRequested;

    public ProfileMenuForm(string initials, string name, string subtitle)
    {
        Theme.StyleForm(this);
        BackColor = Theme.White;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(240, 0); // lebar minimum kartu
        Padding = new Padding(1);        // ruang untuk border 1 px

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, Padding = new Padding(Theme.Md), BackColor = Theme.White,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 1. Header: avatar 40 px + nama tebal + subjudul abu-abu
        var header = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = new Padding(0, 0, 0, Theme.Md - 4), BackColor = Theme.White,
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var avatar = new AvatarCircle { Initials = initials, Size = new Size(40, 40), Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, Theme.Md - 4, 0) };
        var texts = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Anchor = AnchorStyles.Left,
            Margin = new Padding(0), BackColor = Theme.White,
        };
        texts.Controls.Add(new Label { Text = name, AutoSize = true, Font = Theme.F(11f, FontStyle.Bold), ForeColor = Theme.Text, Margin = new Padding(0) });
        texts.Controls.Add(new Label { Text = subtitle, AutoSize = true, Font = Theme.F(9f), ForeColor = Theme.Muted, Margin = new Padding(0, 2, 0, 0) });
        header.Controls.Add(avatar, 0, 0);
        header.Controls.Add(texts, 1, 0);

        // 2. Garis pemisah tipis
        var divider = new Panel { Height = 1, BackColor = Theme.Border, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 0, 0, Theme.Sm) };

        // 3. Baris Keluar
        _logout.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _logout.Margin = new Padding(0);
        _logout.Activated += (_, _) =>
        {
            var callback = LogoutRequested;
            Close(); // menu tertutup dulu, baru konfirmasi tampil
            callback?.Invoke();
        };

        root.Controls.Add(header);
        root.Controls.Add(divider);
        root.Controls.Add(_logout);
        Controls.Add(root);

        Theme.ApplyDpi(this);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            if (!NativeRounding) cp.ClassStyle |= CsDropShadow;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!NativeRounding) return;

        // Sudut membulat halus + bayangan lembut bawaan Windows 11 untuk jendela tanpa border
        var pref = DwmwcpRound;
        DwmSetWindowAttribute(Handle, DwmwaWindowCornerPreference, ref pref, sizeof(int));
        var margins = new Margins { Left = 1, Right = 1, Top = 1, Bottom = 1 };
        DwmExtendFrameIntoClientArea(Handle, ref margins);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (!NativeRounding && Width > 0 && Height > 0)
        {
            using var path = Theme.Round(new Rectangle(0, 0, Width, Height), Theme.Dp(this, CardRadius));
            var old = Region;
            Region = new Region(path);
            old?.Dispose();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Border);
        using var path = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), NativeRounding ? Theme.Dp(this, Theme.Radius) : Theme.Dp(this, CardRadius));
        e.Graphics.DrawPath(pen, path);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _logout.Focus(); // Enter langsung memilih Keluar; Tab berpindah fokus
    }

    // Klik di luar kartu = jendela kehilangan fokus
    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!IsDisposed && Visible) Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Close(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Tampilkan tepat di bawah avatar, rata kanan dengan avatar, dan tetap di dalam jendela / layar.</summary>
    public void ShowBelow(Form owner, Control anchor)
    {
        var size = new Size(Math.Max(GetPreferredSize(Size.Empty).Width, MinimumSize.Width), GetPreferredSize(Size.Empty).Height);
        Size = size;

        var a = anchor.RectangleToScreen(anchor.ClientRectangle);
        var wa = Screen.FromControl(owner).WorkingArea;
        var gap = Theme.Dp(owner, Theme.Sm);

        var minX = Math.Max(owner.Bounds.Left, wa.Left) + gap;
        var maxX = Math.Min(owner.Bounds.Right, wa.Right) - size.Width - gap;
        var x = Math.Max(minX, Math.Min(a.Right - size.Width, maxX)); // rata kanan dengan avatar, dijaga di dalam jendela

        var y = a.Bottom + gap;
        if (y + size.Height > wa.Bottom - gap) y = Math.Max(wa.Top + gap, a.Top - size.Height - gap); // tak muat di bawah -> di atas

        Location = new Point(x, y);
        Show(owner);
    }
}
