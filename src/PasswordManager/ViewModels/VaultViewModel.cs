
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class VaultViewModel : ViewModelBase
{
    private const string AllFields = "Название или логин";
    private const string ServiceField = "Название";
    private const string LoginField = "Логин";
    private readonly VaultSession _session;
    private readonly Action<string, int> _copyToClipboard;
    private readonly Action<VaultEntry?> _editEntry;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _searchField = AllFields;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<VaultEntry> _entries = [];
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private string _status = string.Empty;

    // При смене SelectedEntry команды заново проверяют, доступны ли редактирование и копирование.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyLoginCommand))]
    [NotifyCanExecuteChangedFor(nameof(CopyPasswordCommand))]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private VaultEntry? _selectedEntry;

    internal VaultViewModel(VaultSession session, Action<string, int> copyToClipboard, Action<VaultEntry?> editEntry)
    {
        _session = session;
        _copyToClipboard = copyToClipboard;
        _editEntry = editEntry;
        Title = "Список записей";
        Reload();
    }

    public IReadOnlyList<string> SearchFields { get; } = [AllFields, ServiceField, LoginField];
    public bool HasSelection => SelectedEntry is not null;
    public bool IsEmpty => Entries.Count == 0;
    public string EmptyHint => _session.Entries.Count == 0
        ? "Нажмите «Добавить», чтобы сохранить первый логин и пароль."
        : "Измените запрос или выберите другое поле поиска.";

    internal void Reload()
    {
        var currentId = SelectedEntry?.Id;
        var query = SearchText.Trim();
        // Фильтруем полный список сеанса, чтобы при сокращении запроса снова находить записи.
        Entries = _session.Entries.Where(entry => SearchField switch
        {
            ServiceField => Matches(entry.Service, query),
            LoginField => Matches(entry.Login, query),
            _ => Matches(entry.Service, query) || Matches(entry.Login, query)
        }).OrderBy(entry => entry.Service, StringComparer.CurrentCultureIgnoreCase).ToArray();
        SelectedEntry = Entries.FirstOrDefault(entry => entry.Id == currentId);
        OnPropertyChanged(nameof(EmptyHint));

        Summary = _session.Entries.Count == 0 ? "Хранилище пока пустое." :
            Entries.Count == 0 ? "Записи по этому запросу не найдены." :
            $"Показано {Entries.Count} из {_session.Entries.Count}";
    }

    partial void OnSearchTextChanged(string value) => Reload();
    partial void OnSearchFieldChanged(string value) => Reload();
    partial void OnSelectedEntryChanged(VaultEntry? value) => Status = string.Empty;

    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

    [RelayCommand]
    private void Add()
    {
        ErrorMessage = string.Empty;
        _editEntry(null);
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Edit()
    {
        if (SelectedEntry is { } entry)
        {
            ErrorMessage = string.Empty;
            _editEntry(entry);
        }
    }

    internal void Delete(VaultEntry entry)
    {
        try
        {
            _session.Delete(entry.Id);
            ErrorMessage = string.Empty;
            Reload();
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void CopyLogin()
    {
        if (SelectedEntry is { } entry)
        {
            Copy(() => entry.Login, "Логин скопирован.");
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void CopyPassword()
    {
        if (SelectedEntry is { } entry)
        {
            Copy(() => _session.RevealPassword(entry.Id, entry.Password), "Пароль скопирован.");
        }
    }

    private void Copy(Func<string> getText, string confirmation)
    {
        Status = string.Empty;
        try
        {
            _copyToClipboard(getText(), _session.Preferences.ClipboardSeconds);
            ErrorMessage = string.Empty;
            Status = confirmation;
        }
        catch (ExternalException)
        {
            ErrorMessage = "Буфер обмена занят. Повторите копирование.";
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }

    private static bool Matches(string value, string query) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
}
