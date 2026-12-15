using PasswordManager.Infrastructure;

namespace PasswordManager.ViewModels;

/// <summary>
/// Экран настроек приложения.
/// Смена мастер-пароля, параметры буфера обмена и генератора — блоки 8–9.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel()
    {
        Title = "Настройки";
        Description = "Экран создаётся в блоке 8: смена мастер-пароля с перешифровкой хранилища, "
            + "интервал автоматической очистки буфера обмена, параметры генерации паролей по умолчанию, "
            + "экспорт и импорт резервной копии хранилища.";
    }
}
