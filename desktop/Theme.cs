using System.Drawing.Drawing2D;

namespace LaundrifyDesktop;

public enum ButtonKind { Primary, Ghost, Danger }

/// <summary>Satu sumber tema desktop; nilai diambil dari design tokens web (src/index.css).</summary>
public static class Theme
{
    private static Color C(string hex) => ColorTranslator.FromHtml(hex);

    // Warna
    public static readonly Color Primary = C("#2563EB");
    public static readonly Color PrimaryLight = C("#DBEAFE");
    public static readonly Color PrimaryDark = C("#1E3A5F");
    public static readonly Color Bg = C("#F5F9FF");
    public static readonly Color White = C("#FFFFFF");
    public static readonly Color Text = C("#1F2937");
    public static readonly Color TextSecondary = C("#64748B");
    public static readonly Color Muted = C("#94A3B8");
    public static readonly Color Border = C("#E5E7EB");
    public static readonly Color Success = C("#10B981");
    public static readonly Color Warning = C("#F59E0B");
    public static readonly Color Danger = C("#EF4444");
    public static readonly Color Info = C("#3B82F6");
    public static readonly Color DangerLight = C("#FEE2E2");  // latar hover aksi berbahaya (badge Dibatalkan)
    public static readonly Color DangerDark = C("#991B1B");   // teks aksi berbahaya

    // Spasi (px) dan radius
    public const int Xs = 4, Sm = 8, Md = 16, Lg = 24, Xl = 32;
    public const int Radius = 8, RadiusMd = 12, RadiusLg = 16;

    // Token layout & kontrol, dipakai di semua form (jangan pakai angka sendiri)
    public const int ContentPadding = Lg;   // padding area konten
    public const int CardPadding = Md;      // padding dalam kartu / tabel
    public const int SectionGap = Md;       // jarak antar kartu / bagian
    public const int FieldGap = Md;         // jarak antar field form
    public const int LabelGap = Xs;         // jarak label ke input
    public const int ButtonGap = Sm;        // jarak antar tombol
    public const int ControlHeight = 40;    // tinggi input, dropdown, tombol
    public const int SidebarWidth = 256, HeaderHeight = 73;
    public const int MinWindowWidth = 900, MinWindowHeight = 600;

    /// <summary>Piksel 96-dpi -> piksel layar sesuai DPI kontrol (untuk gambar / ukuran yang dihitung manual).</summary>
    public static int Dp(Control c, int px) => Dp(c.DeviceDpi, px);

    /// <summary>Sama, untuk DPI tertentu (96 = 100%, 120 = 125%, 144 = 150%, 192 = 200%).</summary>
    public static int Dp(int dpi, int px) => (int)Math.Round(px * dpi / 96.0);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> RoundedControls = new();

    /// <summary>Sudut membulat yang ikut menyesuaikan saat ukuran / DPI berubah.</summary>
    public static void RoundCorners(Control c, int radius)
    {
        void Apply()
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using var path = Round(new Rectangle(0, 0, c.Width, c.Height), Dp(c, radius));
            var old = c.Region;
            c.Region = new Region(path);
            old?.Dispose();
        }
        if (RoundedControls.TryGetValue(c, out _)) { Apply(); return; }
        RoundedControls.Add(c, new object());
        c.SizeChanged += (_, _) => Apply();
        c.DpiChangedAfterParent += (_, _) => Apply();
        Apply();
    }

    // Font: Inter bila terpasang, jika tidak Segoe UI
    public static readonly string FontName =
        FontFamily.Families.Any(f => f.Name == "Inter") ? "Inter" : "Segoe UI";

    public static Font F(float pt = 10f, FontStyle style = FontStyle.Regular) => new(FontName, pt, style);

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var d = Math.Max(1, radius * 2);
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Warna badge status, sama dengan web (Badge.css).</summary>
    public static (Color Bg, Color Fg) BadgeColors(string status) => status switch
    {
        "Selesai" or "Aktif" => (C("#D1FAE5"), C("#065F46")),
        "Menunggu" => (C("#FEF3C7"), C("#92400E")),
        "Dalam Proses" => (C("#DBEAFE"), C("#1E40AF")),
        "Dibatalkan" => (C("#FEE2E2"), C("#991B1B")),
        _ => (C("#F1F5F9"), C("#475569")),
    };

    public static void StyleForm(Form f)
    {
        f.BackColor = Bg;
        f.ForeColor = Text;
        f.Font = F();
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control c in root.Controls)
        {
            yield return c;
            foreach (var d in Descendants(c)) yield return d;
        }
    }

    /// <summary>
    /// Skala semua ukuran piksel (ditulis untuk 96 dpi) ke DPI layar: ukuran, padding, margin dan baris/kolom tabel.
    /// Panggil SEKALI per form, setelah semua kontrol ditambahkan dan sebelum form ditampilkan
    /// (AutoScaleMode saja tidak menskala kontrol yang dibuat lewat kode pada layar ber-DPI tinggi).
    /// Perpindahan antar monitor ber-DPI beda ditangani otomatis oleh WinForms (PerMonitorV2).
    /// </summary>
    public static void ApplyDpi(Form f)
    {
        var s = f.DeviceDpi / 96f;
        if (Math.Abs(s - 1f) > 0.01f) f.Scale(new SizeF(s, s));

        // DataGridView: tinggi baris/header dan padding sel tidak ikut Scale
        foreach (var g in Descendants(f).OfType<DataGridView>())
        {
            g.ColumnHeadersHeight = Dp(g, 44);
            g.RowTemplate.Height = Dp(g, 48);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(Dp(g, Md - 4), 0, 0, 0);
            g.DefaultCellStyle.Padding = new Padding(Dp(g, Md - 4), 0, 0, 0);
            foreach (DataGridViewColumn col in g.Columns) col.MinimumWidth = Dp(g, col.Tag is int min ? min : 90);
        }
    }

    public static void StyleButton(Button b, ButtonKind kind = ButtonKind.Primary)
    {
        b.Tag = kind;
        b.FlatStyle = FlatStyle.Flat;
        b.UseVisualStyleBackColor = false;
        b.Cursor = Cursors.Hand;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.Padding = new Padding(Md, Sm, Md, Sm);
        b.MinimumSize = new Size(0, ControlHeight);
        b.Margin = new Padding(0, 0, ButtonGap, 0);
        b.FlatAppearance.BorderSize = kind == ButtonKind.Ghost ? 1 : 0;
        b.FlatAppearance.BorderColor = Border;

        switch (kind)
        {
            case ButtonKind.Primary:
                b.BackColor = Primary; b.ForeColor = White; b.Font = F(10f, FontStyle.Bold);
                b.FlatAppearance.MouseOverBackColor = C("#1D4ED8"); b.FlatAppearance.MouseDownBackColor = C("#1E40AF");
                break;
            case ButtonKind.Danger:
                b.BackColor = Danger; b.ForeColor = White; b.Font = F(10f, FontStyle.Bold);
                b.FlatAppearance.MouseOverBackColor = C("#DC2626"); b.FlatAppearance.MouseDownBackColor = C("#B91C1C");
                break;
            default:
                b.BackColor = White; b.ForeColor = Text; b.Font = F(10f);
                b.FlatAppearance.MouseOverBackColor = Bg; b.FlatAppearance.MouseDownBackColor = PrimaryLight;
                break;
        }

        RoundCorners(b, Radius);
    }

    public static void StyleInput(Control c)
    {
        c.Font = F();
        c.ForeColor = Text;
        switch (c)
        {
            case TextBox t: t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = White; break;
            case NumericUpDown n: n.BorderStyle = BorderStyle.FixedSingle; n.BackColor = White; break;
            case ComboBox cb: cb.FlatStyle = FlatStyle.Flat; cb.BackColor = White; break;
        }
    }

    /// <summary>Terapkan gaya ke semua kontrol di dalam root (input & tombol).</summary>
    public static void StyleTree(Control root)
    {
        foreach (Control c in root.Controls)
        {
            switch (c)
            {
                case Button b: StyleButton(b, b.Tag is ButtonKind k ? k : ButtonKind.Primary); break;
                case TextBox or NumericUpDown or ComboBox:
                    if (c.Parent?.Parent is not FieldBox) StyleInput(c); // di dalam FieldBox sudah di-style
                    break;
                case Label l: if (l.ForeColor == SystemColors.ControlText) l.ForeColor = TextSecondary; break;
            }
            StyleTree(c);
        }
    }

    public static void StyleGrid(DataGridView g)
    {
        g.EnableHeadersVisualStyles = false;
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = White;
        g.GridColor = Border;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 44;
        g.RowTemplate.Height = 48;
        g.RowHeadersVisible = false;
        g.Font = F(10f);

        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = C("#FAFAFA"), ForeColor = Muted, Font = F(8.5f, FontStyle.Bold),
            SelectionBackColor = C("#FAFAFA"), SelectionForeColor = Muted,
            Padding = new Padding(Md - 4, 0, 0, 0), Alignment = DataGridViewContentAlignment.MiddleLeft,
        };
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = White, ForeColor = Text, SelectionBackColor = PrimaryLight, SelectionForeColor = Text,
            Padding = new Padding(Md - 4, 0, 0, 0), Font = F(10f),
        };

        // Hover baris
        g.CellMouseEnter += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < g.Rows.Count) g.Rows[e.RowIndex].DefaultCellStyle.BackColor = Bg;
        };
        g.CellMouseLeave += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < g.Rows.Count) g.Rows[e.RowIndex].DefaultCellStyle.BackColor = White;
        };

        // Badge status (kolom dengan DataPropertyName "Status")
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].DataPropertyName != "Status") return;
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
            // Satu rutinitas badge untuk semua status (Badge.Draw), diposisikan di dalam sel dengan padding yang sama dengan teks sel lain
            var left = Dp(g, Md - 4);
            var slot = new Rectangle(e.CellBounds.X + left, e.CellBounds.Y, e.CellBounds.Width - left - Dp(g, Xs), e.CellBounds.Height);
            Badge.Draw(e.Graphics!, g, slot, Convert.ToString(e.Value) ?? "");
            e.Handled = true;
        };
    }
}
