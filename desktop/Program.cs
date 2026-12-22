namespace LaundrifyDesktop;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Login -> MainForm; "Keluar" (DialogResult.Retry) kembali ke login.
        while (true)
        {
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            using var main = new MainForm();
            Application.Run(main);
            if (main.DialogResult != DialogResult.Retry) return;
        }
    }
}
