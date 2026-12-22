using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PasswordManager.Services;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class SettingsView : UserControl
{
    private const string BackupFilter = "Резервные копии JSON (*.json)|*.json";

    public SettingsView()
    {
        InitializeComponent();
        Unloaded += (_, _) =>
        {
            CurrentPassword.Clear();
            NewPassword.Clear();
            Confirmation.Clear();
            BackupPassword.Clear();
        };
    }

    private void ChangePassword_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel settings)
        {
            using var current = new PasswordInput(CurrentPassword);
            using var password = new PasswordInput(NewPassword);
            using var confirmation = new PasswordInput(Confirmation);
            settings.ChangePassword(current.Value, password.Value, confirmation.Value);
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = $"passwords-{DateTime.Now:yyyy-MM-dd-HHmmss}.vault.json",
            Title = "Сохранить зашифрованную копию",
            DefaultExt = ".json",
            OverwritePrompt = true,
            Filter = BackupFilter
        };
        if (DataContext is SettingsViewModel settings && ChooseFile(dialog, settings))
        {
            settings.ExportBackup(dialog.FileName);
        }
    }

    private void SelectFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = BackupFilter, Title = "Выбрать резервную копию" };
        if (DataContext is SettingsViewModel settings && ChooseFile(dialog, settings))
        {
            BackupPassword.Clear();
            settings.SelectBackup(dialog.FileName);
            BackupPassword.Focus();
        }
    }

    private bool ChooseFile(FileDialog dialog, SettingsViewModel settings)
    {
        settings.Status = string.Empty;
        settings.ErrorMessage = string.Empty;
        try
        {
            return dialog.ShowDialog(Window.GetWindow(this)) == true;
        }
        catch (COMException)
        {
            settings.ErrorMessage = "Не удалось открыть окно выбора файла.";
            return false;
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            settings.ErrorMessage = message;
            return false;
        }
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel settings)
        {
            using var password = new PasswordInput(BackupPassword);
            settings.ImportBackup(password.Value, ConfirmReplacement);
        }
    }

    private bool ConfirmReplacement(int entryCount)
    {
        var question = $"Количество записей в копии — {entryCount}.\n\n" +
            "Заменить все текущие записи и настройки содержимым копии? " +
            "Для входа сохранится текущий мастер-пароль.";
        return MessageBox.Show(Window.GetWindow(this), question, "Восстановление хранилища",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }
}
