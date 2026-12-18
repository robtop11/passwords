
using System.Windows;
using System.Windows.Controls;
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
        Unloaded += (_, _) => EntryPassword.Clear();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is EntryEditorViewModel viewModel && viewModel.Save(EntryPassword.Password))
        {
            EntryPassword.Clear();
        }
    }
}
