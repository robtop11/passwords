
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PasswordManager.Services;

internal static class VaultErrors
{
    public static string? Message(Exception error) => error switch
    {
        AuthenticationTagMismatchException => "Неверный мастер-пароль или повреждены зашифрованные данные.",
        CryptographicException => "Не удалось выполнить шифрование или расшифровку данных.",
        InvalidDataException or ArgumentException => error.Message,
        JsonException => "Содержимое хранилища повреждено.",
        FileNotFoundException or DirectoryNotFoundException => "Файл или папка не найдены.",
        DbUpdateConcurrencyException => "Файл хранилища изменился. Заблокируйте хранилище и войдите снова.",
        SqliteException { SqliteErrorCode: 1 or 11 or 26 } => "Файл хранилища повреждён или имеет неверный формат.",
        SqliteException { SqliteErrorCode: 8 } => "Файл хранилища доступен только для чтения.",
        SqliteException { SqliteErrorCode: 13 } => "На диске недостаточно места для сохранения хранилища.",
        SqliteException { SqliteErrorCode: 5 or 6 } => "Хранилище занято. Повторите операцию.",
        DbUpdateException { InnerException: SqliteException cause } => Message(cause),
        UnauthorizedAccessException or System.Security.SecurityException => "Нет доступа к файлу или папке.",
        SqliteException or DbUpdateException or IOException =>
            "Не удалось открыть или сохранить файл. Проверьте права доступа и свободное место на диске.",
        _ => null
    };
}
