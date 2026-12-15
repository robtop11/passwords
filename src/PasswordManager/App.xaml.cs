using System.Windows;
using PasswordManager.Infrastructure;
using PasswordManager.Services;
using PasswordManager.ViewModels;
using PasswordManager.Views;

namespace PasswordManager;

/// <summary>
/// Точка входа приложения: собирает зависимости (навигация, экраны)
/// и открывает главное окно.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var navigation = new NavigationService(new Dictionary<Type, Func<ViewModelBase>>
        {
            [typeof(LoginViewModel)] = () => new LoginViewModel(),
            [typeof(VaultViewModel)] = () => new VaultViewModel(),
            [typeof(EntryEditorViewModel)] = () => new EntryEditorViewModel(),
            [typeof(PasswordGeneratorViewModel)] = () => new PasswordGeneratorViewModel(),
            [typeof(SettingsViewModel)] = () => new SettingsViewModel()
        });

        var mainWindow = new MainWindow
        {
            DataContext = new MainViewModel(navigation)
        };

        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
