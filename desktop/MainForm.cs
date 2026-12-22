using LaundrifyDesktop.Models;
using LaundrifyDesktop.Services;

namespace LaundrifyDesktop;

/// <summary>Layout sama dengan web: sidebar + header + area konten.</summary>
public class MainForm : Form
{
    // Tinggi minimum halaman Pelanggan (kartu + tabel + riwayat); di bawahnya halaman bisa di-scroll
    private const int CustomerPageMinHeight = 880;

    private sealed record CategoryOption(string Label, string Value)
    {
        public override string ToString() => Label;
    }

    private readonly ApiClient _api = ApiClient.Instance;
    private readonly SocketService _socket;
    private readonly ToastHost _toast;
    private readonly NotifyIcon _tray = new() { Icon = SystemIcons.Information, Visible = true, Text = "Laundrify" };
    private readonly Dictionary<string, DateTime> _local = new();

    // Kerangka
    private readonly Label _title = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _subtitle = new() { AutoSize = true, Margin = new Padding(0) };
    private readonly Label _conn = new() { Text = "● Menyambung...", ForeColor = Theme.Muted, AutoSize = true };
    private readonly ProfileBadge _profile = new();
    private readonly TableLayoutPanel _nav = new();
    private readonly Dictionary<string, (NavButton Nav, Panel Page)> _pages = new();

    // Pelanggan (kartu statistik + tabel)
    private readonly Label[] _statValues = new Label[4];
    private readonly Label[] _statSubtitles = new Label[4];
    private readonly DateTimePicker _statMonth = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MMMM yyyy", ShowUpDown = true, Width = 150 };
    private List<Order> _allOrders = new(); // semua pesanan (tanpa filter), untuk statistik & riwayat pelanggan
    private readonly DataGridView _custGrid = NewGrid();
    private readonly DataGridView _custOrders = NewGrid();
    private readonly TextBox _custSearch = new() { PlaceholderText = "Cari nama / email / WhatsApp...", Width = 320 };
    private List<Customer> _customers = new();

    // Layanan
    private readonly DataGridView _svcGrid = NewGrid();
    private readonly ComboBox _svcCategory = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Label _svcEmpty = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.TextSecondary,
        Font = Theme.F(10.5f), Visible = false, BackColor = Color.Transparent,
    };
    private List<Service> _services = new();

    // Pesanan
    private readonly DataGridView _orderGrid = NewGrid();
    private readonly ComboBox _orderFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly TextBox _orderSearch = new() { PlaceholderText = "Cari ID / pelanggan / layanan...", Width = 320 };
    private List<Order> _orders = new();
    private Panel? _customerPage;

    public MainForm()
    {
        Text = "Laundrify Desktop";
        Size = new Size(1280, 780);
        MinimumSize = new Size(Theme.MinWindowWidth, Theme.MinWindowHeight);
        StartPosition = FormStartPosition.CenterScreen;
        Theme.StyleForm(this);

        // Urutan Add penting untuk docking: konten dulu, lalu header, lalu sidebar (sidebar paling luar).
        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Theme.ContentPadding), BackColor = Theme.Bg };
        Controls.Add(content);
        Controls.Add(BuildHeader());
        Controls.Add(BuildSidebar());

        AddPage(content, "pesanan", "Pesanan", "orders", BuildOrders());
        AddPage(content, "layanan", "Layanan", "services", BuildServices());
        AddPage(content, "pelanggan", "Pelanggan", "customers", BuildCustomers());
        Navigate("pesanan"); // rute awal web ("/") = Pesanan

        Theme.ApplyDpi(this); // skala semua ukuran ke DPI layar (100% / 125% / 150% / 200%)
        if (_customerPage != null) _customerPage.AutoScrollMinSize = new Size(0, Theme.Dp(this, CustomerPageMinHeight));

        _toast = new ToastHost(this);

        _socket = new SocketService(_api.BaseUrl, _api.Token!);
        _socket.ServerEvent += OnServerEvent;

        Load += async (_, _) =>
        {
            UpdateProfileName();
            await RefreshAll();
            try
            {
                await _socket.ConnectAsync();
                _conn.Text = "● Terhubung realtime";
                _conn.ForeColor = Theme.Success;
            }
            catch (Exception ex)
            {
                _conn.Text = "● Realtime gagal";
                _conn.ForeColor = Theme.Danger;
                _toast.Show("Realtime gagal: " + ex.Message, ToastKind.Error);
            }
        };
        Resize += (_, _) => UpdateProfileName();
        FormClosed += (_, _) => { _tray.Visible = false; _tray.Dispose(); _socket.Dispose(); };
    }

    /// <summary>Layar sempit: cukup avatar (seperti web).</summary>
    private void UpdateProfileName() => _profile.SetShowName(ClientSize.Width >= Theme.Dp(this, 1000));

    // ---------- kerangka: sidebar, header, navigasi ----------
    private Control BuildSidebar()
    {
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Left, Width = Theme.SidebarWidth, ColumnCount = 1, RowCount = 2, BackColor = Theme.White,
        };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, Theme.HeaderHeight));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Baris logo (tinggi sama dengan header)
        var logoRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(Theme.Lg, 0, Theme.Lg, 0), BackColor = Theme.White,
        };
        logoRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        logoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var logoBox = new Panel { Size = new Size(28, 28), BackColor = Theme.Primary, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, Theme.Sm, 0) };
        Theme.RoundCorners(logoBox, Theme.Radius);
        logoBox.Paint += (_, e) => Icons.DrawLogo(e.Graphics, logoBox.Size);
        var logoText = new Label
        {
            Text = "Laundrify", Font = Theme.F(14f, FontStyle.Bold), ForeColor = Theme.PrimaryDark,
            AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0),
        };
        logoRow.Controls.Add(logoBox, 0, 0);
        logoRow.Controls.Add(logoText, 1, 0);

        // Daftar menu
        _nav.Dock = DockStyle.Fill;
        _nav.ColumnCount = 1;
        _nav.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
        _nav.Padding = new Padding(Theme.Sm, Theme.Md, Theme.Sm, Theme.Sm);
        _nav.BackColor = Theme.White;
        _nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        sidebar.Controls.Add(logoRow, 0, 0);
        sidebar.Controls.Add(_nav, 0, 1);

        sidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            e.Graphics.DrawLine(pen, 0, logoRow.Bottom - 1, sidebar.Width, logoRow.Bottom - 1);
        };
        return sidebar;
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = Theme.HeaderHeight, ColumnCount = 2, RowCount = 1,
            Padding = new Padding(Theme.Lg, 0, Theme.Lg, 0), BackColor = Theme.White,
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        _title.Font = Theme.F(14.5f, FontStyle.Bold);
        _title.ForeColor = Theme.Text;
        _subtitle.Font = Theme.F(9f);
        _subtitle.ForeColor = Theme.Muted;
        var titles = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Anchor = AnchorStyles.Left,
            Margin = new Padding(0), BackColor = Theme.White,
        };
        titles.Controls.Add(_title);
        titles.Controls.Add(_subtitle);

        // Kanan: status koneksi + avatar admin (satu tempat yang sama di semua halaman)
        _profile.SetUser(_api.Username);
        _profile.Click += (_, _) => ShowProfileMenu();

        var right = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0), BackColor = Theme.White,
        };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        right.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _conn.Font = Theme.F(9f);
        _conn.Anchor = AnchorStyles.None;
        _conn.Margin = new Padding(0, 0, Theme.Md, 0);
        _profile.Anchor = AnchorStyles.None;
        _profile.Margin = new Padding(0);
        right.Controls.Add(_conn, 0, 0);
        right.Controls.Add(_profile, 1, 0);

        header.Controls.Add(titles, 0, 0);
        header.Controls.Add(right, 1, 0);
        return header;
    }

    /// <summary>Kartu dropdown di bawah avatar admin; menutup sendiri saat klik di luar / Esc / setelah memilih aksi.</summary>
    private void ShowProfileMenu()
    {
        var menu = new ProfileMenuForm(_profile.Initials, _profile.DisplayName, "Administrator Laundrify");
        menu.LogoutRequested += () => BeginInvoke(async () => await Logout());
        menu.ShowBelow(this, _profile);
    }

    private async Task Logout()
    {
        if (!Dialogs.Confirm(this, "Keluar", "Yakin ingin keluar?", "Keluar")) return;

        await _api.LogoutAsync(); // POST /auth/logout + hapus token di memori
        DialogResult = DialogResult.Retry; // kembali ke form login
        Close();
    }

    private void AddPage(Panel content, string key, string title, string icon, Panel page)
    {
        page.Dock = DockStyle.Fill;
        page.Visible = false;
        page.Tag = title;
        content.Controls.Add(page);

        var btn = new NavButton { Text = title, IconName = icon, Dock = DockStyle.Top };
        btn.Click += (_, _) => Navigate(key);
        _nav.Controls.Add(btn);
        _pages[key] = (btn, page);
    }

    private void Navigate(string key)
    {
        foreach (var (k, v) in _pages)
        {
            v.Page.Visible = k == key;
            v.Nav.SetActive(k == key);
        }
        var title = (string)_pages[key].Page.Tag!;
        _title.Text = title;
        _subtitle.Text = $"{title} · Selamat datang kembali, Admin";
    }

    // ---------- helpers ----------
    private static DataGridView NewGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoGenerateColumns = false,
            // Kolom mengisi lebar tersedia secara proporsional; scroll horizontal hanya bila lebar minimum tak cukup
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };
        Theme.StyleGrid(g);
        return g;
    }

    /// <param name="weight">Bobot lebar kolom relatif terhadap kolom lain.</param>
    private static void Col(DataGridView g, string header, string prop, string? format = null, float weight = 100, int minWidth = 90)
    {
        var c = new DataGridViewTextBoxColumn
        {
            HeaderText = header.ToUpperInvariant(), DataPropertyName = prop, FillWeight = weight, MinimumWidth = minWidth,
            Tag = minWidth, // lebar minimum dalam piksel 96-dpi; diskala di Theme.ApplyDpi
        };
        if (format != null) c.DefaultCellStyle.Format = format;
        g.Columns.Add(c);
    }

    private static Button Btn(string text, Func<Task> onClick, ButtonKind kind = ButtonKind.Primary)
    {
        var b = new Button { Text = text };
        Theme.StyleButton(b, kind);
        b.Click += async (_, _) => await onClick();
        return b;
    }

    /// <summary>Baris alat di atas tabel: input / dropdown berukuran sama dengan tombol, jarak 8 px, membungkus bila sempit.</summary>
    private static FlowLayoutPanel Bar(params Control[] items)
    {
        var p = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = Theme.Bg,
            Padding = new Padding(0), Margin = new Padding(0, 0, 0, Theme.SectionGap),
        };
        foreach (var c in items)
        {
            switch (c)
            {
                case TextBox or ComboBox:
                    var width = c.Width;
                    p.Controls.Add(new FieldBox(c) { Width = width, Margin = new Padding(0, 0, Theme.ButtonGap, Theme.ButtonGap) });
                    break;
                case Label l:
                    l.AutoSize = false;
                    l.TextAlign = ContentAlignment.MiddleLeft;
                    l.ForeColor = Theme.TextSecondary;
                    l.Height = Theme.ControlHeight;
                    // diukur pada DPI layar, diubah ke piksel 96-dpi karena seluruh form di-skala sesudahnya (Theme.ApplyDpi)
                    l.Width = (int)(TextRenderer.MeasureText(l.Text, Theme.F()).Width * 96f / l.DeviceDpi) + Theme.Sm;
                    l.Margin = new Padding(0, 0, Theme.ButtonGap, Theme.ButtonGap);
                    p.Controls.Add(l);
                    break;
                default:
                    c.Margin = new Padding(0, 0, Theme.ButtonGap, Theme.ButtonGap);
                    p.Controls.Add(c);
                    break;
            }
        }
        return p;
    }

    private static RoundedPanel Card(Control inner)
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill };
        inner.Dock = DockStyle.Fill;
        card.Controls.Add(inner);
        return card;
    }

    /// <summary>Jalankan aksi API; sukses = toast dari pesan API, gagal = toast error.</summary>
    private async Task Run(Func<Task> action, bool showSuccess = true)
    {
        try
        {
            await action();
            if (showSuccess && _api.LastMessage != null) _toast.Show(_api.LastMessage, ToastKind.Success);
        }
        catch (ApiException ex)
        {
            _toast.Show(ex.Message, ToastKind.Error);
        }
    }

    private void MarkLocal(string key) => _local[key] = DateTime.UtcNow;
    private bool IsLocal(string key) => _local.TryGetValue(key, out var t) && (DateTime.UtcNow - t).TotalSeconds < 5;

    // ---------- realtime: satu langganan di form utama, toast tampil di halaman mana pun ----------
    // dipanggil di UI thread (SocketService memakai SynchronizationContext)
    private async void OnServerEvent(string ev, string? id, string? message)
    {
        await Task.Delay(300); // tunggu respons HTTP yang menandai perubahan lokal
        if (IsLocal($"{ev}:{id}")) return; // aksi sendiri sudah menampilkan satu toast

        var text = message ?? $"{ev} {id}";
        _toast.Show(text, ToastKind.Info);
        if (!ReferenceEquals(Form.ActiveForm, this)) _tray.ShowBalloonTip(3000, "Laundrify", text, ToolTipIcon.Info);

        try
        {
            if (ev.StartsWith("order")) await ReloadOrders();
            else if (ev.StartsWith("customer")) await LoadCustomers();
            else if (ev.StartsWith("service")) await LoadServices(); // pilihan kategori tetap
        }
        catch (ApiException) { /* toast error sudah cukup di aksi berikutnya */ }
    }

    private async Task RefreshAll()
    {
        await Run(async () =>
        {
            await LoadCustomers();
            await LoadServices();
            await ReloadOrders();
        }, showSuccess: false);
    }

    // ---------- Pelanggan ----------
    private Panel BuildCustomers()
    {
        // Halaman bisa di-scroll bila jendela lebih pendek dari tinggi minimum isi
        var page = new Panel { BackColor = Theme.Bg, AutoScroll = true, AutoScrollMinSize = new Size(0, CustomerPageMinHeight) };
        _customerPage = page;
        Col(_custGrid, "ID", "Id", weight: 70); Col(_custGrid, "Nama Pelanggan", "Name", weight: 130); Col(_custGrid, "Email", "Email", weight: 150);
        Col(_custGrid, "WhatsApp", "Whatsapp", weight: 100); Col(_custGrid, "Alamat", "Address", weight: 160); Col(_custGrid, "Terdaftar", "RegDate", weight: 90);
        Col(_custOrders, "ID Pesanan", "Id", weight: 120); Col(_custOrders, "Layanan", "Service", weight: 130); Col(_custOrders, "Tanggal", "Date", weight: 90);
        Col(_custOrders, "Status", "Status", weight: 100, minWidth: 150); Col(_custOrders, "Total", "Amount", "Rp #,##0", 100);

        _custSearch.TextChanged += (_, _) => ApplyCustomerFilter();
        _custGrid.SelectionChanged += (_, _) => ShowCustomerHistory();
        _statMonth.ValueChanged += (_, _) => UpdateStats();

        var bar = Bar(
            _custSearch,
            Btn("Tambah Pelanggan", async () => await EditCustomer(null)),
            Btn("Ubah", async () =>
            {
                if (SelectedCustomer() is { } sel) await EditCustomer(sel);
            }, ButtonKind.Ghost));

        var history = new RoundedPanel { Dock = DockStyle.Fill };
        var historyTitle = new Label
        {
            Text = "Riwayat Pesanan Pelanggan Terpilih", Dock = DockStyle.Top, Height = 32,
            Font = Theme.F(10.5f, FontStyle.Bold), ForeColor = Theme.Text, BackColor = Color.Transparent,
        };
        history.Controls.Add(_custOrders);
        history.Controls.Add(historyTitle);

        var customersCard = Card(_custGrid);
        customersCard.Margin = new Padding(0, 0, 0, Theme.SectionGap);
        history.Margin = new Padding(0);

        // Baris: kartu statistik, alat, tabel pelanggan, riwayat
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Theme.Bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        var stats = BuildStatCards();
        stats.Dock = DockStyle.Fill;
        bar.Dock = DockStyle.Fill;
        root.Controls.Add(stats, 0, 0);
        root.Controls.Add(bar, 0, 1);
        root.Controls.Add(customersCard, 0, 2);
        root.Controls.Add(history, 0, 3);
        page.Controls.Add(root);
        return page;
    }

    /// <summary>Empat kartu statistik seperti StatCard di web; 4 per baris, jadi 2 per baris bila jendela sempit.</summary>
    private FlowLayoutPanel BuildStatCards()
    {
        var flow = new FlowLayoutPanel { AutoSize = true, WrapContents = true, BackColor = Theme.Bg, Margin = new Padding(0), Padding = new Padding(0) };

        (string Title, string Icon, Color Fg, string BgHex)[] defs =
        {
            ("Total Pelanggan", "customers", Theme.Primary, "#DBEAFE"),
            ("Pelanggan Baru", "user-plus", Theme.Success, "#D1FAE5"),
            ("Pelanggan Kembali", "refresh", ColorTranslator.FromHtml("#8B5CF6"), "#EDE9FE"),
            ("Pesanan Aktif", "clock", Theme.Warning, "#FEF3C7"),
        };
        var cards = new List<RoundedPanel>();
        for (var i = 0; i < 4; i++)
        {
            var d = defs[i];
            var card = new RoundedPanel { Height = 148, Width = 240 };
            var inner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var iconBox = new Panel { Size = new Size(44, 44), BackColor = ColorTranslator.FromHtml(d.BgHex), Anchor = AnchorStyles.Top | AnchorStyles.Left, Margin = new Padding(0, 0, Theme.Md, 0) };
            Theme.RoundCorners(iconBox, Theme.RadiusMd);
            iconBox.Paint += (_, e) => Icons.Draw(e.Graphics, d.Icon, new Rectangle(iconBox.Width / 4, iconBox.Height / 4, iconBox.Width / 2, iconBox.Height / 2), d.Fg);

            var texts = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0) };
            var title = new Label { Text = d.Title, ForeColor = Theme.TextSecondary, Font = Theme.F(9.5f), AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
            var value = new Label { Text = "-", Font = Theme.F(17f, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
            var sub = new Label { Text = " ", ForeColor = Theme.Muted, Font = Theme.F(8.5f), AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
            _statValues[i] = value;
            _statSubtitles[i] = sub;
            texts.Controls.Add(title);
            texts.Controls.Add(value);
            texts.Controls.Add(sub);
            if (i == 1)
            {
                // Pilih bulan, seperti input bulan di kartu "Pelanggan Baru" web
                _statMonth.Font = Theme.F(9f);
                _statMonth.Margin = new Padding(0, Theme.Xs, 0, 0);
                texts.Controls.Add(_statMonth);
            }

            inner.Controls.Add(iconBox, 0, 0);
            inner.Controls.Add(texts, 1, 0);
            card.Controls.Add(inner);
            cards.Add(card);
            flow.Controls.Add(card);
        }

        void Reflow()
        {
            var avail = flow.Parent?.ClientSize.Width ?? flow.ClientSize.Width;
            if (avail <= 0) return;
            var gap = Theme.Dp(flow, Theme.SectionGap);
            var perRow = avail >= Theme.Dp(flow, 1000) ? 4 : 2;
            var w = (avail - gap * (perRow - 1)) / perRow;
            for (var i = 0; i < cards.Count; i++)
            {
                cards[i].Width = w;
                cards[i].Margin = new Padding(0, 0, i % perRow == perRow - 1 ? 0 : gap, gap);
            }
        }
        flow.ParentChanged += (_, _) =>
        {
            if (flow.Parent != null) { flow.Parent.Resize += (_, _) => Reflow(); Reflow(); }
        };
        flow.HandleCreated += (_, _) => Reflow();
        return flow;
    }

    private async Task EditCustomer(Customer? existing)
    {
        using var dlg = new CustomerDialog(existing, _customers, c =>
            existing == null ? _api.CreateCustomerAsync(c) : _api.UpdateCustomerAsync(c));
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Saved == null) return;

        MarkLocal($"{(existing == null ? "customer:created" : "customer:updated")}:{dlg.Saved.Id}");
        if (_api.LastMessage != null) _toast.Show(_api.LastMessage, ToastKind.Success);
        await Run(LoadCustomers, showSuccess: false);
    }

    private Customer? SelectedCustomer() => _custGrid.CurrentRow?.DataBoundItem as Customer;

    private void ApplyCustomerFilter()
    {
        var t = _custSearch.Text.Trim().ToLowerInvariant();
        _custGrid.DataSource = _customers.Where(c => t == "" || c.Name.ToLowerInvariant().Contains(t)
            || c.Email.ToLowerInvariant().Contains(t) || c.Whatsapp.Contains(t)).ToList();
    }

    private async Task LoadCustomers()
    {
        _customers = await _api.GetCustomersAsync() ?? new();
        ApplyCustomerFilter();
        UpdateStats();
    }

    /// <summary>Muat ulang semua pesanan: tabel Pesanan (dengan filter) + data statistik / riwayat pelanggan.</summary>
    private async Task ReloadOrders()
    {
        await LoadOrders();
        _allOrders = await _api.GetOrdersAsync() ?? new();
        UpdateStats();
        ShowCustomerHistory();
    }

    private static string NormalizeName(string? name) => (name ?? "").Trim().ToLowerInvariant();

    /// <summary>Sama dengan getCustomerOrders di web: cocokkan lewat CustomerId; nama hanya untuk data lama.</summary>
    private List<Order> OrdersOf(Customer customer) => _allOrders.Where(o =>
    {
        if (!string.IsNullOrEmpty(o.CustomerId)) return o.CustomerId == customer.Id;
        var matches = _customers.Where(c => NormalizeName(c.Name) == NormalizeName(o.Customer)).ToList();
        return matches.Count == 1 && matches[0].Id == customer.Id;
    }).ToList();

    /// <summary>Perhitungan sama dengan stats di web (Pelanggan.tsx) supaya angkanya cocok antar platform.</summary>
    private void UpdateStats()
    {
        var month = _statMonth.Value.ToString("yyyy-MM");
        var total = _customers.Count;
        var newCustomers = _customers.Count(c => c.RegDate != null && c.RegDate.StartsWith(month));
        var returning = _customers.Count(c => OrdersOf(c).Count >= 2);
        var percent = total > 0
            ? ((double)returning / total * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            : "0";
        var active = _allOrders.Count(o => o.Status == "Dalam Proses");

        _statValues[0].Text = total.ToString();
        _statValues[1].Text = newCustomers.ToString();
        _statSubtitles[1].Text = $"Bulan {month}";
        _statValues[2].Text = returning.ToString();
        _statSubtitles[2].Text = $"{percent}% dari total";
        _statValues[3].Text = active.ToString();
    }

    private void ShowCustomerHistory()
    {
        _custOrders.DataSource = SelectedCustomer() is { } c ? OrdersOf(c) : null;
    }

    // ---------- Layanan ----------
    private Panel BuildServices()
    {
        var page = new Panel { BackColor = Theme.Bg };
        Col(_svcGrid, "Nama Layanan", "Name", weight: 150); Col(_svcGrid, "Harga", "Price", "Rp #,##0", 90); Col(_svcGrid, "Satuan", "Unit", weight: 70);
        Col(_svcGrid, "Kategori", "Category", weight: 130); Col(_svcGrid, "Waktu", "ProcessingTime", weight: 90);
        Col(_svcGrid, "Min. Pesanan", "MinOrder", "0.##", 90); Col(_svcGrid, "Status", "Status", weight: 90, minWidth: 130);

        // Filter kategori (urutan & nilai sama dengan web): Semua Kategori, Laundry kiloan, Laundry satuan, Laundry express
        _svcCategory.Items.Add(new CategoryOption("Semua Kategori", "Semua"));
        _svcCategory.Items.Add(new CategoryOption("Laundry kiloan", "Laundry kiloan"));
        _svcCategory.Items.Add(new CategoryOption("Laundry satuan", "Laundry satuan"));
        _svcCategory.Items.Add(new CategoryOption("Laundry express", "Laundry express"));
        _svcCategory.SelectedIndex = 0;
        _svcCategory.SelectedIndexChanged += (_, _) => ApplyServiceFilter();

        var bar = Bar(
            new Label { Text = "Kategori:" }, _svcCategory,
            Btn("Tambah Layanan", async () =>
            {
                var s = Dialogs.EditService(this, null);
                if (s == null) return;
                await Run(async () =>
                {
                    var saved = await _api.CreateServiceAsync(s);
                    MarkLocal($"service:created:{saved!.Id}");
                    await LoadServices();
                });
            }),
            Btn("Ubah", async () =>
            {
                if (_svcGrid.CurrentRow?.DataBoundItem is not Service sel) return;
                var s = Dialogs.EditService(this, sel);
                if (s == null) return;
                await Run(async () =>
                {
                    var saved = await _api.UpdateServiceAsync(s);
                    MarkLocal($"service:updated:{saved!.Id}");
                    await LoadServices();
                });
            }, ButtonKind.Ghost),
            Btn("Hapus", async () =>
            {
                if (_svcGrid.CurrentRow?.DataBoundItem is not Service sel) return;
                if (MessageBox.Show(this, $"Hapus layanan {sel.Name}?", "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                await Run(async () =>
                {
                    await _api.DeleteServiceAsync(sel.Id);
                    MarkLocal($"service:deleted:{sel.Id}");
                    await LoadServices();
                });
            }, ButtonKind.Danger));

        var card = new RoundedPanel { Dock = DockStyle.Fill };
        _svcGrid.Dock = DockStyle.Fill;
        card.Controls.Add(_svcGrid);
        card.Controls.Add(_svcEmpty);
        page.Controls.Add(card);
        page.Controls.Add(bar);
        return page;
    }

    private static bool SameCategory(string? a, string? b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Terapkan filter kategori ke daftar yang sudah dimuat (tanpa endpoint baru); pilihan tidak di-reset saat reload.</summary>
    private void ApplyServiceFilter()
    {
        var value = (_svcCategory.SelectedItem as CategoryOption)?.Value ?? "Semua";
        var list = value == "Semua" ? _services.ToList() : _services.Where(s => SameCategory(s.Category, value)).ToList();
        _svcGrid.DataSource = list;

        var empty = list.Count == 0;
        _svcGrid.Visible = !empty;
        _svcEmpty.Visible = empty;
        _svcEmpty.Text = _services.Count == 0 ? "Belum ada layanan." : "Tidak ada layanan yang cocok dengan kategori ini.";
    }

    private async Task LoadServices()
    {
        _services = await _api.GetServicesAsync() ?? new();
        ApplyServiceFilter();
    }

    // ---------- Pesanan ----------
    private Panel BuildOrders()
    {
        var page = new Panel { BackColor = Theme.Bg };
        Col(_orderGrid, "ID", "Id", weight: 120); Col(_orderGrid, "Pelanggan", "Customer", weight: 130); Col(_orderGrid, "Layanan", "Service", weight: 120);
        Col(_orderGrid, "Jumlah", "Weight", "0.##", 70); Col(_orderGrid, "Tanggal", "Date", weight: 90);
        Col(_orderGrid, "Status", "Status", weight: 100, minWidth: 150); Col(_orderGrid, "Total", "Amount", "Rp #,##0", 100);

        _orderFilter.Items.Add("Semua");
        _orderFilter.Items.AddRange(OrderStatuses.All.Cast<object>().ToArray());
        _orderFilter.SelectedIndex = 0;
        _orderFilter.SelectedIndexChanged += async (_, _) => await Run(LoadOrders, false);
        var searchTimer = new System.Windows.Forms.Timer { Interval = 400 };
        searchTimer.Tick += async (_, _) => { searchTimer.Stop(); await Run(LoadOrders, false); };
        _orderSearch.TextChanged += (_, _) => { searchTimer.Stop(); searchTimer.Start(); };

        var bar = Bar(
            new Label { Text = "Status:" }, _orderFilter, _orderSearch,
            Btn("Tambah Pesanan", async () =>
            {
                if (_customers.Count == 0) await Run(LoadCustomers, false);
                if (_services.Count == 0) await Run(LoadServices, false);
                var o = Dialogs.NewOrder(this, _customers, _services);
                if (o == null) return;
                await Run(async () =>
                {
                    var saved = await _api.CreateOrderAsync(o);
                    MarkLocal($"order:created:{saved!.Id}");
                    await ReloadOrders();
                });
            }),
            Btn("Ubah Status", async () =>
            {
                if (_orderGrid.CurrentRow?.DataBoundItem is not Order sel) return;
                var st = Dialogs.PickStatus(this, sel.Status);
                if (st == null || st == sel.Status) return;
                await Run(async () =>
                {
                    await _api.UpdateOrderStatusAsync(sel.Id, st);
                    MarkLocal($"order:updated:{sel.Id}");
                    await ReloadOrders();
                });
            }, ButtonKind.Ghost),
            Btn("Hapus", async () =>
            {
                if (_orderGrid.CurrentRow?.DataBoundItem is not Order sel) return;
                if (MessageBox.Show(this, $"Hapus pesanan {sel.Id}?", "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                await Run(async () =>
                {
                    await _api.DeleteOrderAsync(sel.Id);
                    MarkLocal($"order:deleted:{sel.Id}");
                    await ReloadOrders();
                });
            }, ButtonKind.Danger));

        page.Controls.Add(Card(_orderGrid));
        page.Controls.Add(bar);
        return page;
    }

    private async Task LoadOrders()
    {
        var status = _orderFilter.SelectedIndex > 0 ? (string)_orderFilter.SelectedItem! : null;
        _orders = await _api.GetOrdersAsync(status, _orderSearch.Text) ?? new();
        _orderGrid.DataSource = _orders;
    }
}
