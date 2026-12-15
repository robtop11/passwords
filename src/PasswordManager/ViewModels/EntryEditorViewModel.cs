using PasswordManager.Infrastructure;

namespace PasswordManager.ViewModels;

/// <summary>
/// Экран просмотра и редактирования одной записи.
/// Форма и валидация полей — блок 6.
/// </summary>
public sealed class EntryEditorViewModel : ViewModelBase
{
    public EntryEditorViewModel()
    {
        Title = "Карточка записи";
        Description = "Экран создаётся в блоке 6: просмотр и редактирование полей записи "
            + "(название сервиса, логин, пароль, URL, заметки), генерация пароля для текущей записи, "
            + "сохранение изменений и отмена ввода.";
    }
}
