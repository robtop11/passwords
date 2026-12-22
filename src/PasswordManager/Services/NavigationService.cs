using PasswordManager.Infrastructure;

namespace PasswordManager.Services;

/// Хранит историю переходов между моделями представления текущего сеанса.
public sealed class NavigationService : INavigationService
{
    private readonly Stack<ViewModelBase> _history = new();

    public ViewModelBase? CurrentViewModel { get; private set; }

    public bool CanGoBack => _history.Count > 0;

    public event EventHandler? CurrentViewModelChanged;

    public void Show(ViewModelBase viewModel, bool resetHistory = false)
    {
        if (resetHistory)
        {
            _history.Clear();
        }
        else if (ReferenceEquals(CurrentViewModel, viewModel))
        {
            return;
        }
        else if (CurrentViewModel is not null)
        {
            _history.Push(CurrentViewModel);
        }

        SetCurrentViewModel(viewModel);
    }

    public void GoBack()
    {
        if (_history.Count == 0)
        {
            return;
        }

        SetCurrentViewModel(_history.Pop());
    }

    private void SetCurrentViewModel(ViewModelBase viewModel)
    {
        CurrentViewModel = viewModel;
        CurrentViewModelChanged?.Invoke(this, EventArgs.Empty);
    }
}
