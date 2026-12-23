
using System.Windows;
using System.Windows.Controls;
using PasswordManager.ViewModels;

namespace PasswordManager.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => MasterPassword.Focus();
    }

    private void Submit_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not LoginViewModel viewModel)
        {
            return;
        }

        // В конце метода using вызывает Dispose у обоих объектов PasswordInput и очищает временные данные.
        using var password = new PasswordInput(MasterPassword);
        using var confirmation = new PasswordInput(Confirmation);
        viewModel.Submit(password.Value, confirmation.Value);
        if (IsLoaded)
        {
            MasterPassword.Focus();
        }
    }
}
