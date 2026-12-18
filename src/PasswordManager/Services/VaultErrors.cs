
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
        InvalidDataException or ArgumentException => error.Message,
        JsonException => "Содержимое хранилища повреждено.",
        FileNotFoundException => "Файл хранилища не найден.",
        DbUpdateConcurrencyException => "Хранилище изменено в другом окне. Заблокируйте его и войдите снова.",
        SqliteException { SqliteErrorCode: 11 or 26 } => "Файл хранилища повреждён.",
        SqliteException { SqliteErrorCode: 5 or 6 } => "Хранилище занято. Повторите операцию.",
        DbUpdateException { InnerException: SqliteException cause } => Message(cause),
        SqliteException or DbUpdateException or UnauthorizedAccessException or IOException =>
            "Не удалось открыть или сохранить хранилище. Проверьте права доступа и свободное место на диске.",
        _ => null
    };
}
