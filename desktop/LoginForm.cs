using LaundrifyDesktop.Services;

namespace LaundrifyDesktop;

public class LoginForm : Form
{
    // Alamat server tidak diisi di form; ubah lewat variabel lingkungan LAUNDRIFY_API_URL bila perlu.
    // 127.0.0.1 (bukan "localhost"): "localhost" dicoba lewat IPv6 dulu sehingga permintaan pertama tertunda ~2 detik karena server hanya mendengar IPv4.
    private static readonly string ServerUrl = Environment.GetEnvironmentVariable("LAUNDRIFY_API_URL") ?? "http://127.0.0.1:3001";
    // Username selalu kosong saat login dibuka: tanpa nilai bawaan dan tanpa "pengguna terakhir"
    private readonly TextBox _user = new() { PlaceholderText = "Masukkan username" };
    private readonly TextBox _pass = new() { UseSystemPasswordChar = true };
    private readonly Button _login = new() { Text = "Masuk", Tag = ButtonKind.Primary };
    private readonly Label _error = new() { ForeColor = Theme.Danger, AutoSize = true, MaximumSize = new Size(400, 0) };

    public LoginForm()
    {
        Text = "Laundrify Desktop - Login";
        Theme.StyleForm(this);
        StartPosition = FormStartPosition.CenterScreen;

        // Bisa diubah ukurannya, di-minimize, dan di-maximize; kartu login selalu di tengah.
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        ClientSize = new Size(900, 700);
        MinimumSize = new Size(Theme.MinWindowWidth / 2 + Theme.Xl * 4, 640);

        // Satu sel yang memenuhi jendela; kontrol dengan Anchor = None otomatis di tengah (horizontal & vertikal)
        var host = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, BackColor = Theme.Bg, AutoScroll = true };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        host.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(host);

        var card = new RoundedPanel
        {
            Anchor = AnchorStyles.None, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(500, 0), Padding = new Padding(Theme.Xl),
        };
        host.Controls.Add(card, 0, 0);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, BackColor = Color.Transparent,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.Controls.Add(layout);

        var logo = new Panel { Size = new Size(64, 64), BackColor = Theme.Primary, Margin = new Padding(0, 0, 0, Theme.Md) };
        Theme.RoundCorners(logo, Theme.RadiusMd);
        logo.Paint += (_, e) => Icons.DrawLogo(e.Graphics, logo.Size);

        var title = new Label
        {
            Text = "Laundrify", Font = Theme.F(22f, FontStyle.Bold), ForeColor = Theme.PrimaryDark,
            AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0),
        };
        var sub = new Label
        {
            Text = "Masuk sebagai admin", Font = Theme.F(11f), ForeColor = Theme.TextSecondary,
            AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, Theme.Xs, 0, Theme.Lg),
        };

        Control Field(string label, TextBox input)
        {
            input.Font = Theme.F(12f);
            var group = new TableLayoutPanel
            {
                ColumnCount = 1, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, Theme.FieldGap), BackColor = Color.Transparent,
            };
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            group.Controls.Add(new Label
            {
                Text = label, AutoSize = true, Font = Theme.F(10.5f), ForeColor = Theme.TextSecondary,
                BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, Theme.LabelGap),
            });
            var box = new FieldBox(input, Theme.ControlHeight + Theme.Sm) { Dock = DockStyle.Top, Margin = new Padding(0) };
            group.Controls.Add(box);
            return group;
        }

        _login.Dock = DockStyle.Top;
        _login.Margin = new Padding(0, Theme.Sm, 0, Theme.Sm);
        _error.BackColor = Color.Transparent;
        _error.Font = Theme.F(10f);
        _error.Margin = new Padding(0);

        layout.Controls.Add(logo);
        layout.Controls.Add(title);
        layout.Controls.Add(sub);
        layout.Controls.Add(Field("Username", _user));
        layout.Controls.Add(Field("Password", _pass));
        layout.Controls.Add(_login);
        layout.Controls.Add(_error);

        Theme.StyleTree(this);
        _login.AutoSize = false;
        _login.Height = Theme.ControlHeight + Theme.Sm; // tombol sedikit lebih tinggi, setara tinggi input login
        _login.Font = Theme.F(11f, FontStyle.Bold);

        Theme.ApplyDpi(this);

        AcceptButton = _login; // Enter = Masuk
        _login.Click += async (_, _) => await DoLogin();
    }

    // Fokus awal di Username; urutan Tab: Username -> Password -> Masuk (urutan kontrol ditambahkan); Enter = Masuk
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _user.Focus();
    }

    private async Task DoLogin()
    {
        _error.Text = "";
        if (string.IsNullOrWhiteSpace(_user.Text) || string.IsNullOrEmpty(_pass.Text))
        {
            _error.Text = "Username dan password wajib diisi";
            (string.IsNullOrWhiteSpace(_user.Text) ? _user : _pass).Focus();
            return;
        }

        _login.Enabled = false;
        _login.Text = "Masuk...";
        try
        {
            await ApiClient.Instance.LoginAsync(ServerUrl, _user.Text.Trim(), _pass.Text);
            DialogResult = DialogResult.OK;
        }
        catch (ApiException ex)
        {
            _error.Text = ex.Message;
        }
        finally
        {
            _login.Enabled = true;
            _login.Text = "Masuk";
        }
    }
}
