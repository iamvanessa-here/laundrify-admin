using System.Text.RegularExpressions;
using LaundrifyDesktop.Models;
using LaundrifyDesktop.Services;

namespace LaundrifyDesktop;

/// <summary>Satu kolom form: kotak input (border merah saat error) + pesan error di bawahnya.</summary>
internal sealed class ValidatedField
{
    public readonly TextBox Input = new() { Multiline = false };
    public readonly FieldBox Box;
    public readonly Label Error = new() { ForeColor = Theme.Danger, AutoSize = true, Visible = false, Font = Theme.F(9f), BackColor = Color.Transparent };

    public ValidatedField(bool multiline = false)
    {
        Input.Multiline = multiline;
        Box = new FieldBox(Input, multiline ? Theme.ControlHeight * 2 : Theme.ControlHeight);
        // Hapus error begitu field diubah
        Input.TextChanged += (_, _) => SetError(null);
    }

    public string Value => Input.Text.Trim();

    public void SetError(string? message)
    {
        var hasError = !string.IsNullOrEmpty(message);
        Error.Text = message ?? "";
        Error.Visible = hasError;
        Box.Invalid = hasError;
    }
}

/// <summary>Form tambah / ubah pelanggan dengan validasi per field (sama dengan AddCustomerModal di web).</summary>
public sealed class CustomerDialog : FormDialog
{
    private static readonly Regex EmailRegex = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);

    private readonly Customer? _existing;
    private readonly List<Customer> _all;
    private readonly Func<Customer, Task<Customer?>> _save;

    private readonly ValidatedField _name = new();
    private readonly ValidatedField _email = new();
    private readonly ValidatedField _whatsapp = new();
    private readonly ValidatedField _address = new(multiline: true);
    private readonly Label _general = new() { ForeColor = Theme.Danger, AutoSize = true, Visible = false };

    /// <summary>Hasil dari API setelah berhasil disimpan.</summary>
    public Customer? Saved { get; private set; }

    /// <param name="all">Semua pelanggan, untuk cek duplikat email / WhatsApp.</param>
    /// <param name="save">Memanggil API (create / update); dijalankan hanya bila semua validasi lolos.</param>
    public CustomerDialog(Customer? existing, List<Customer> all, Func<Customer, Task<Customer?>> save)
        : base(existing == null ? "Tambah Pelanggan Baru" : "Ubah Pelanggan", () => null)
    {
        _existing = existing;
        _all = all;
        _save = save;

        _name.Input.Text = existing?.Name;
        _email.Input.Text = existing?.Email;
        _whatsapp.Input.Text = existing?.Whatsapp;
        _address.Input.Text = existing?.Address;
        foreach (var f in new[] { _name, _email, _whatsapp, _address }) f.SetError(null);

        // WhatsApp: hanya angka, termasuk saat paste
        _whatsapp.Input.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9')) e.Handled = true;
        };
        _whatsapp.Input.TextChanged += (_, _) =>
        {
            var digits = new string(_whatsapp.Input.Text.Where(c => c >= '0' && c <= '9').ToArray());
            if (digits == _whatsapp.Input.Text) return;
            var caret = _whatsapp.Input.SelectionStart;
            _whatsapp.Input.Text = digits;
            _whatsapp.Input.SelectionStart = Math.Min(caret, digits.Length);
        };

        AddRow("Nama Pelanggan", _name.Box, required: true, below: _name.Error);
        AddRow("Email", _email.Box, required: true, below: _email.Error);
        AddRow("Nomor WhatsApp", _whatsapp.Box, required: true, below: _whatsapp.Error);
        AddRow("Alamat Utama (opsional)", _address.Box, below: _address.Error);
        AddRow("", _general);
        Finish(Submit);
    }

    private async Task Submit()
    {
        _general.Visible = false;

        // Nilai di-trim sebelum divalidasi
        var name = _name.Value;
        var email = _email.Value;
        var whatsapp = _whatsapp.Value;
        var address = _address.Value;
        var invalid = new List<ValidatedField>();

        void Fail(ValidatedField f, string message)
        {
            f.SetError(message);
            invalid.Add(f);
        }

        if (name == "") Fail(_name, "Nama pelanggan wajib diisi");

        if (email == "") Fail(_email, "Email wajib diisi");
        else if (!EmailRegex.IsMatch(email)) Fail(_email, "Format email tidak valid");

        if (whatsapp == "") Fail(_whatsapp, "Nomor WhatsApp wajib diisi");

        // Duplikat dengan pelanggan lain (pelanggan yang sedang diubah diabaikan)
        if (!invalid.Contains(_email) && _all.Any(c => c.Id != _existing?.Id &&
                (string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase) || (whatsapp != "" && c.Whatsapp == whatsapp))))
        {
            Fail(_email, "Email atau WhatsApp sudah terdaftar");
        }

        if (invalid.Count > 0)
        {
            // fokus ke field pertama yang salah (urutan form)
            foreach (var f in new[] { _name, _email, _whatsapp, _address })
            {
                if (invalid.Contains(f)) { f.Input.Focus(); break; }
            }
            return;
        }

        OkButton.Enabled = false;
        OkButton.Text = "Menyimpan...";
        try
        {
            Saved = await _save(new Customer { Id = _existing?.Id ?? "", Name = name, Email = email, Whatsapp = whatsapp, Address = address });
            DialogResult = DialogResult.OK;
        }
        catch (ApiException ex) when (ex.StatusCode == 409)
        {
            // Respons duplikat dari API ditampilkan sama seperti cek lokal
            _email.SetError("Email atau WhatsApp sudah terdaftar");
            _email.Input.Focus();
        }
        catch (ApiException ex)
        {
            _general.Text = ex.Message;
            _general.Visible = true;
        }
        finally
        {
            OkButton.Enabled = true;
            OkButton.Text = "Simpan";
        }
    }
}
