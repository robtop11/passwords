
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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

        var password = ReadPassword(MasterPassword);
        char[] confirmation = [];
        try
        {
            confirmation = ReadPassword(Confirmation);
            viewModel.Submit(password, confirmation);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(password.AsSpan()));
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(confirmation.AsSpan()));
            MasterPassword.Clear();
            Confirmation.Clear();
            if (IsLoaded)
            {
                MasterPassword.Focus();
            }
        }
    }

    private static char[] ReadPassword(PasswordBox box)
    {
        using var password = box.SecurePassword;
        var characters = new char[password.Length];
        var pointer = Marshal.SecureStringToGlobalAllocUnicode(password);
        try
        {
            Marshal.Copy(pointer, characters, 0, characters.Length);
            return characters;
        }
        finally
        {
            Marshal.ZeroFreeGlobalAllocUnicode(pointer);
        }
    }
}
