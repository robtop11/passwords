
using System.Windows;
using System.Windows.Controls;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class VaultView : UserControl
{
    public VaultView()
    {
        InitializeComponent();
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
