
using System.IO;
using System.Windows;
using PasswordManager.Services;
using PasswordManager.Storage;
using PasswordManager.ViewModels;
using PasswordManager.Views;

namespace PasswordManager;

public partial class App : Application
{
    private VaultSession? _session;
    private ClipboardService? _clipboard;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var repository = new VaultRepository(Path.Combine(profile, "PasswordManager", "vault.db"));
        // При запуске создаём один сеанс и передаём его через MainViewModel всем экранам.
        var session = _session = new VaultSession(repository);
        var clipboard = _clipboard = new ClipboardService();
        var navigation = new NavigationService();

        MainWindow = new MainWindow { DataContext = new MainViewModel(navigation, session, clipboard) };
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _clipboard?.Dispose();
        _session?.Dispose();
        base.OnExit(e);
    }
}
