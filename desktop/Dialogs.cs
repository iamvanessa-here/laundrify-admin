using LaundrifyDesktop.Models;

namespace LaundrifyDesktop;

/// <summary>
/// Dialog form standar: label di atas input, field berjarak Theme.FieldGap, isi bisa di-scroll,
/// tombol Simpan / Batal di kanan bawah. Lebar tetap; tinggi menyesuaikan isi dan tetap muat di layar kecil.
/// Enter = Simpan, Esc = Batal.
/// </summary>
public class FormDialog : Form
{
    private readonly int _dialogWidth;

    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.White };
    private readonly TableLayoutPanel _body = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1, BackColor = Theme.White,
    };
    private readonly Panel _footer = new() { Dock = DockStyle.Bottom, AutoSize = true, BackColor = Theme.White };
    private readonly FlowLayoutPanel _buttons = new()
    {
        Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
        Padding = new Padding(Theme.Lg, Theme.Md, Theme.Lg, Theme.Md), BackColor = Theme.White,
    };
    private readonly Func<string?> _validate;
    private Func<Task>? _onSubmit;

    protected Button OkButton { get; } = new() { Text = "Simpan", Tag = ButtonKind.Primary };

    public FormDialog(string title, Func<string?> validate, int width = 480)
    {
        _dialogWidth = width;
        _validate = validate;
        Text = title;
        Theme.StyleForm(this);
        BackColor = Theme.White;
        StartPosition = FormStartPosition.CenterParent; // di tengah jendela induk
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _scroll.Padding = new Padding(Theme.Lg, Theme.Lg, Theme.Lg, Theme.Md);
        _body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _scroll.Controls.Add(_body);
        Controls.Add(_scroll);
        Controls.Add(_footer);
    }

    /// <summary>Satu field: label (opsional tanda * merah), kontrol input, dan kontrol di bawahnya (mis. pesan error).</summary>
    public void AddRow(string label, Control control, bool required = false, Control? below = null)
    {
        // Setiap field dibungkus satu grup supaya jarak antar field konsisten walau pesan error tampil / hilang
        var group = new TableLayoutPanel
        {
            ColumnCount = 1, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, Theme.FieldGap), BackColor = Color.Transparent,
        };
        group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        if (label != "")
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, Theme.LabelGap), BackColor = Color.Transparent };
            row.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Theme.TextSecondary, Margin = new Padding(0), Font = Theme.F(10f) });
            if (required) row.Controls.Add(new Label { Text = " *", AutoSize = true, ForeColor = Theme.Danger, Margin = new Padding(0), Font = Theme.F(10f, FontStyle.Bold) });
            group.Controls.Add(row);
        }

        Control field = control is TextBox { Multiline: false } or ComboBox or NumericUpDown ? new FieldBox(control) : control;
        field.Margin = new Padding(0);
        field.Dock = DockStyle.Top;
        group.Controls.Add(field);

        if (below != null)
        {
            below.Margin = new Padding(0, Theme.LabelGap, 0, 0);
            group.Controls.Add(below);
        }
        _body.Controls.Add(group);
    }

    /// <summary>Tambah tombol dan hitung ukuran dialog. Dengan onSubmit, tombol Simpan menjalankannya (tanpa validasi bawaan).</summary>
    public void Finish(Func<Task>? onSubmit = null, string okText = "Simpan", ButtonKind okKind = ButtonKind.Primary)
    {
        _onSubmit = onSubmit;
        OkButton.Text = okText;
        OkButton.Tag = okKind;
        var cancel = new Button { Text = "Batal", Tag = ButtonKind.Ghost, DialogResult = DialogResult.Cancel };
        _buttons.Controls.Add(cancel); // RightToLeft: tombol pertama = paling kanan
        _buttons.Controls.Add(OkButton);
        _footer.Controls.Add(_buttons);
        _footer.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, 0, _footer.Width, 0);
        };

        AcceptButton = OkButton;
        CancelButton = cancel;
        Theme.StyleTree(this);
        Theme.StyleButton(OkButton, okKind);
        Theme.StyleButton(cancel, ButtonKind.Ghost);
        Theme.ApplyDpi(this);

        OkButton.Click += async (_, _) =>
        {
            if (_onSubmit != null) { await _onSubmit(); return; }
            var err = _validate();
            if (err != null) { MessageBox.Show(this, err, "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            DialogResult = DialogResult.OK;
        };
    }

    private bool _loaded;

    /// <summary>Tinggi dialog yang pas untuk isinya, dibatasi 90% area kerja layar (sisanya di-scroll) supaya muat di layar kecil.</summary>
    private int FittingClientHeight(int width)
    {
        var padding = _scroll.Padding;
        var bodyHeight = _body.GetPreferredSize(new Size(width - padding.Horizontal, 0)).Height + padding.Vertical;
        var footerHeight = _buttons.GetPreferredSize(new Size(width, 0)).Height;
        var maxHeight = (int)(Screen.FromControl(this).WorkingArea.Height * 0.9) - (Height - ClientSize.Height);
        return Math.Min(bodyHeight + footerHeight, Math.Max(maxHeight, 200));
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // Lebar tetap; tinggi mengikuti isi
        var width = Theme.Dp(this, _dialogWidth);
        ClientSize = new Size(width, FittingClientHeight(width));
        if (Owner != null || Parent != null) CenterToParent(); else CenterToScreen();

        // Isi bertambah tinggi (mis. pesan error muncul): dialog ikut membesar sampai batas layar
        _loaded = true;
        _body.SizeChanged += (_, _) =>
        {
            if (!_loaded) return;
            var h = FittingClientHeight(ClientSize.Width);
            if (h <= ClientSize.Height) return;
            ClientSize = new Size(ClientSize.Width, h);
            if (Owner != null || Parent != null) CenterToParent(); else CenterToScreen();
        };
    }
}

public static class Dialogs
{
    /// <summary>Dialog konfirmasi bergaya sama dengan dialog lain (Batal + tombol aksi). True bila aksi dikonfirmasi.</summary>
    public static bool Confirm(IWin32Window owner, string title, string message, string confirmText, ButtonKind kind = ButtonKind.Danger)
    {
        var text = new Label { Text = message, AutoSize = true, Font = Theme.F(10.5f), ForeColor = Theme.Text };
        using var dlg = new FormDialog(title, () => null, width: 400);
        dlg.AddRow("", text);
        dlg.Finish(okText: confirmText, okKind: kind);
        return dlg.ShowDialog(owner) == DialogResult.OK;
    }

    public static Service? EditService(IWin32Window owner, Service? existing)
    {
        var name = new TextBox { Text = existing?.Name ?? "" };
        var price = new NumericUpDown { Maximum = 100000000, DecimalPlaces = 0, ThousandsSeparator = true, Value = existing?.Price ?? 0 };
        var unit = new TextBox { Text = existing?.Unit ?? "kg" };
        var category = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        category.Items.AddRange(new object[] { "Laundry kiloan", "Laundry satuan", "Laundry express" });
        category.SelectedItem = existing?.Category ?? "Laundry kiloan";
        if (category.SelectedIndex < 0) category.SelectedIndex = 0;
        var time = new TextBox { Text = existing?.ProcessingTime ?? "2 hari" };
        var min = new NumericUpDown { Maximum = 100000, DecimalPlaces = 2, Value = existing?.MinOrder ?? 1 };
        var status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        status.Items.AddRange(new object[] { "Aktif", "Nonaktif" });
        status.SelectedItem = existing?.Status ?? "Aktif";
        if (status.SelectedIndex < 0) status.SelectedIndex = 0;

        using var dlg = new FormDialog(existing == null ? "Tambah Layanan" : "Ubah Layanan", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) return "Nama layanan wajib diisi";
            if (price.Value <= 0) return "Harga harus lebih dari 0";
            if (string.IsNullOrWhiteSpace(unit.Text)) return "Satuan wajib diisi";
            if (string.IsNullOrWhiteSpace(time.Text)) return "Waktu pengerjaan wajib diisi";
            return null;
        });
        dlg.AddRow("Nama Layanan", name, required: true);
        dlg.AddRow("Harga", price, required: true);
        dlg.AddRow("Satuan", unit);
        dlg.AddRow("Kategori", category);
        dlg.AddRow("Waktu Pengerjaan", time);
        dlg.AddRow("Min. Pesanan", min);
        dlg.AddRow("Status", status);
        dlg.Finish();

        if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
        return new Service
        {
            Id = existing?.Id ?? 0,
            Name = name.Text.Trim(),
            Price = price.Value,
            Unit = unit.Text.Trim(),
            Category = (string)category.SelectedItem!,
            ProcessingTime = time.Text.Trim(),
            MinOrder = min.Value,
            Status = (string)status.SelectedItem!,
            IsPopular = existing?.IsPopular ?? false,
        };
    }

    /// <summary>Form pesanan baru; total dihitung otomatis = jumlah x harga layanan.</summary>
    public static Order? NewOrder(IWin32Window owner, List<Customer> customers, List<Service> services)
    {
        var active = services.Where(s => s.Status == "Aktif").ToList();
        if (customers.Count == 0 || active.Count == 0)
        {
            MessageBox.Show(owner, "Harus ada minimal satu pelanggan dan satu layanan aktif.", "Pesanan", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        var cust = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", DataSource = customers.ToList() };
        var svc = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Name", DataSource = active };
        var qty = new NumericUpDown { DecimalPlaces = 2, Minimum = 0, Maximum = 100000, Value = 1 };
        var status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        // Saat membuat pesanan hanya Menunggu / Dalam Proses; status lain lewat Ubah Status.
        status.Items.AddRange(OrderStatuses.ForCreate.Cast<object>().ToArray());
        status.SelectedIndex = 0;
        var total = new Label { AutoSize = true, Font = Theme.F(10.5f, FontStyle.Bold), ForeColor = Theme.Primary };
        var hint = new Label { AutoSize = true, ForeColor = Theme.Muted };

        void Recalc()
        {
            var s = (Service?)svc.SelectedItem;
            if (s == null) return;
            hint.Text = $"Minimal {s.MinOrder:0.##} {s.Unit} - Rp {s.Price:N0}/{s.Unit}";
            total.Text = $"Rp {(qty.Value * s.Price):N0}";
        }
        svc.SelectedIndexChanged += (_, _) => Recalc();
        qty.ValueChanged += (_, _) => Recalc();

        using var dlg = new FormDialog("Tambah Pesanan", () =>
        {
            var s = (Service)svc.SelectedItem!;
            if (qty.Value <= 0) return "Jumlah wajib diisi";
            if (qty.Value < s.MinOrder) return $"Minimal {s.MinOrder:0.##} {s.Unit}";
            return null;
        });
        dlg.AddRow("Pelanggan", cust, required: true);
        dlg.AddRow("Layanan", svc, required: true);
        dlg.AddRow("Jumlah", qty, required: true, below: hint);
        dlg.AddRow("Status", status);
        dlg.AddRow("Total", total);
        dlg.Finish();
        // SelectedItem combo baru terisi setelah handle dibuat, jadi hitung ulang saat dialog tampil
        dlg.Load += (_, _) => Recalc();
        dlg.Shown += (_, _) => Recalc();
        Recalc();

        if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
        var c = (Customer)cust.SelectedItem!;
        var sv = (Service)svc.SelectedItem!;
        return new Order
        {
            CustomerId = c.Id,
            Customer = c.Name,
            Service = sv.Name,
            Date = DateTime.Now.ToString("yyyy-MM-dd"),
            Status = (string)status.SelectedItem!,
            Amount = qty.Value * sv.Price,
            Weight = qty.Value,
        };
    }

    public static string? PickStatus(IWin32Window owner, string current)
    {
        var status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        status.Items.AddRange(OrderStatuses.All.Cast<object>().ToArray());
        status.SelectedItem = current;
        using var dlg = new FormDialog("Ubah Status Pesanan", () => null);
        dlg.AddRow("Status", status);
        dlg.Finish();
        return dlg.ShowDialog(owner) == DialogResult.OK ? (string?)status.SelectedItem : null;
    }
}
