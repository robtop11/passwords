using PasswordManager.Infrastructure;

namespace PasswordManager.Services;

public interface INavigationService
{
    ViewModelBase? CurrentViewModel { get; }

    bool CanGoBack { get; }

    event EventHandler? CurrentViewModelChanged;

    void Show(ViewModelBase viewModel, bool resetHistory = false);

   
    void GoBack();
}
