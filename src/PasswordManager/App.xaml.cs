
using System.IO;
using System.Windows;
using PasswordManager.Infrastructure;
using PasswordManager.Services;
using PasswordManager.Storage;
using PasswordManager.ViewModels;
using PasswordManager.Views;

namespace PasswordManager;

public partial class App : Application
{
    private VaultSession? _session;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var repository = new VaultRepository(Path.Combine(profile, "PasswordManager", "vault.db"));
        _session = new VaultSession(repository);
        var navigation = new NavigationService(new Dictionary<Type, Func<ViewModelBase>>
        {
            [typeof(PasswordGeneratorViewModel)] = () => new PasswordGeneratorViewModel(),
            [typeof(SettingsViewModel)] = () => new SettingsViewModel()
        });

        MainWindow = new MainWindow { DataContext = new MainViewModel(navigation, _session) };
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _session?.Dispose();
        base.OnExit(e);
    }
}
