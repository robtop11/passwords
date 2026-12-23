using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class EntryEditorView : UserControl
{
    private bool _edited;
    private bool _switching;

    public EntryEditorView()
    {
        InitializeComponent();
        EntryPassword.PasswordChanged += (_, _) =>
        {
            _edited = true;
            StoredPasswordMask.Visibility = Visibility.Collapsed;
        };
        VisiblePassword.TextChanged += (_, _) => _edited = true;
        Loaded += (_, _) =>
        {
            if (DataContext is EntryEditorViewModel viewModel)
            {
                ShowMask(viewModel.HasPassword);
            }
            Service.Focus();
        };
        Unloaded += (_, _) =>
        {
            _switching = true;
            RevealPassword.IsChecked = false;
            ShowMask(false);
            _switching = false;
        };
    }

    private bool IsPasswordRevealed => RevealPassword.IsChecked == true;

    private void ShowMask(bool hasPassword)
    {
        VisiblePassword.Clear();
        VisiblePassword.Visibility = Visibility.Collapsed;
        EntryPassword.Clear();
        EntryPassword.Visibility = Visibility.Visible;
        // Точки рисуются отдельно. Для маски не нужно расшифровывать пароль и заполнять поле ввода.
        StoredPasswordMask.Visibility = hasPassword ? Visibility.Visible : Visibility.Collapsed;
        EntryPassword.ToolTip = hasPassword ? "Введите новый пароль, чтобы заменить сохранённый." : null;
        PasswordLabel.Target = EntryPassword;
        _edited = false;
    }

    // Неизменённый пароль остаётся шифротекстом при сохранении других полей.
    private bool CaptureChanges(EntryEditorViewModel viewModel, bool wasVisible)
    {
        if (!_edited)
        {
            return true;
        }

        if (wasVisible)
        {
            return viewModel.SetPassword(VisiblePassword.Text);
        }

        using var input = new PasswordInput(EntryPassword, clear: false);
        return viewModel.SetPassword(input.Value);
    }

    private void TogglePassword(object sender, RoutedEventArgs e)
    {
        if (_switching || DataContext is not EntryEditorViewModel viewModel)
        {
            return;
        }

        var reveal = IsPasswordRevealed;
        var captured = CaptureChanges(viewModel, wasVisible: !reveal);
        var text = captured && reveal ? viewModel.RevealPassword() : string.Empty;
        if (!captured || text is null)
        {
            _switching = true;
            RevealPassword.IsChecked = !reveal;
            _switching = false;
            return;
        }

        if (reveal)
        {
            EntryPassword.Clear();
            StoredPasswordMask.Visibility = Visibility.Collapsed;
            EntryPassword.Visibility = Visibility.Collapsed;
            VisiblePassword.Text = text;
            VisiblePassword.Visibility = Visibility.Visible;
            PasswordLabel.Target = VisiblePassword;
            _edited = false;
        }
        else
        {
            ShowMask(viewModel.HasPassword);
        }
    }

    private void Generate_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is EntryEditorViewModel viewModel)
        {
            var password = viewModel.GeneratePassword();
            if (IsPasswordRevealed)
            {
                VisiblePassword.Text = password;
            }
            else
            {
                EntryPassword.Password = password;
            }
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is EntryEditorViewModel viewModel &&
            CaptureChanges(viewModel, IsPasswordRevealed) && viewModel.Save())
        {
            ShowMask(false);
        }
    }

    private void BlockPlaintextCopy(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = false;
        e.Handled = true;
    }
}
