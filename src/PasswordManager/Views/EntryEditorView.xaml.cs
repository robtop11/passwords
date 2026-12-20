using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class EntryEditorView : UserControl
{
    public EntryEditorView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is EntryEditorViewModel viewModel)
            {
                EntryPassword.Password = viewModel.InitialPassword;
            }
            Service.Focus();
        };
        Unloaded += (_, _) =>
        {
            EntryPassword.Clear();
            VisiblePassword.Clear();
            RevealPassword.IsChecked = false;
        };
    }

    private bool IsPasswordRevealed => RevealPassword.IsChecked == true;

    private void TogglePassword(object sender, RoutedEventArgs e)
    {
        if (IsPasswordRevealed)
        {
            VisiblePassword.Text = EntryPassword.Password;
            EntryPassword.Clear();
            EntryPassword.Visibility = Visibility.Collapsed;
            VisiblePassword.Visibility = Visibility.Visible;
            PasswordLabel.Target = VisiblePassword;
        }
        else
        {
            EntryPassword.Password = VisiblePassword.Text;
            VisiblePassword.Clear();
            VisiblePassword.Visibility = Visibility.Collapsed;
            EntryPassword.Visibility = Visibility.Visible;
            PasswordLabel.Target = EntryPassword;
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
        if (DataContext is EntryEditorViewModel viewModel)
        {
            var password = IsPasswordRevealed ? VisiblePassword.Text : EntryPassword.Password;
            if (viewModel.Save(password))
            {
                EntryPassword.Clear();
                VisiblePassword.Clear();
            }
        }
    }

    private void BlockPlaintextCopy(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = false;
        e.Handled = true;
    }
}
