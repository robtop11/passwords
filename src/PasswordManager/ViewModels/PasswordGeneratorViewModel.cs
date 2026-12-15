using PasswordManager.Infrastructure;

namespace PasswordManager.ViewModels;

/// <summary>
/// Экран генератора паролей.
/// Генерация на криптостойком ГПСЧ — блок 7.
/// </summary>
public sealed class PasswordGeneratorViewModel : ViewModelBase
{
    public PasswordGeneratorViewModel()
    {
        Title = "Генератор паролей";
        Description = "Экран создаётся в блоке 7: генерация случайных паролей с настраиваемой длиной "
            + "и набором символов (строчные и прописные буквы, цифры, специальные символы), "
            + "оценка стойкости и копирование результата в буфер обмена.";
    }
}
