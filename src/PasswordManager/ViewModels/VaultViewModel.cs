using PasswordManager.Infrastructure;

namespace PasswordManager.ViewModels;

/// <summary>
/// Главный экран со списком сохранённых записей.
/// Поиск, фильтрация и работа с записями — блок 5.
/// </summary>
public sealed class VaultViewModel : ViewModelBase
{
    public VaultViewModel()
    {
        Title = "Список записей";
        Description = "Экран создаётся в блоке 5: перечень учётных данных, поиск и фильтрация "
            + "по названию сервиса или логину, добавление, редактирование и удаление записей, "
            + "копирование логина и пароля в буфер обмена.";
    }

    /// <summary>Количество записей в хранилище (пока не реализовано).</summary>
    public int EntriesCount => 0;
}
