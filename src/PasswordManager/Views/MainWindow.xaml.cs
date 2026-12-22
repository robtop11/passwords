using System.Windows;

namespace PasswordManager.Views;

/// Главное окно приложения: боковое меню и область текущего экрана.
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
    }
}
