using PasswordManager.Infrastructure;

namespace PasswordManager.ViewModels;

/// <summary>
/// Экран входа по мастер-паролю.
/// Создание мастер-пароля при первом запуске и аутентификация — блок 4.
/// </summary>
public sealed class LoginViewModel : ViewModelBase
{
    public LoginViewModel()
    {
        Title = "Вход по мастер-паролю";
        Description = "Экран создаётся в блоке 4: задание мастер-пароля при первом запуске, "
            + "вход по нему при последующих запусках и сообщение об ошибке при неверном пароле.";
    }

    /// <summary>Признак первого запуска (хранилище ещё не создано).</summary>
    public bool IsFirstRun => true;
}
