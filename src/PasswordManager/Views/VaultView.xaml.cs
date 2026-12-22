
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class VaultView : UserControl
{
    private Window? _window;

    public VaultView()
    {
        InitializeComponent();
        // Обрабатываем сочетания и при фокусе в боковом меню.
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window is not null)
            {
                _window.PreviewKeyDown += OnShortcut;
            }
        };
        Unloaded += (_, _) =>
        {
            if (_window is not null)
            {
                _window.PreviewKeyDown -= OnShortcut;
                _window = null;
            }
        };
    }

    private void OnShortcut(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || DataContext is not VaultViewModel vault)
        {
            return;
        }

        if (e.Key == Key.F)
        {
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.N)
        {
            vault.AddCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void Row_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && sender is DataGridRow { IsSelected: true } &&
            DataContext is VaultViewModel viewModel && viewModel.HasSelection)
        {
            viewModel.EditCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is VaultViewModel { SelectedEntry: { } entry } viewModel &&
            MessageBox.Show(Window.GetWindow(this), $"Удалить запись «{entry.Service}»?",
                "Удаление записи", MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) == MessageBoxResult.Yes)
        {
            viewModel.Delete(entry);
        }
    }
}
