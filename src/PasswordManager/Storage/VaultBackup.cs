using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PasswordManager.Storage;

/// <summary>В JSON попадают только поля зашифрованного снимка.</summary>
internal static class VaultBackup
{
    private const int MaximumFileSize = 64 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public static EncryptedVault Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        ValidateSize(stream);
        try
        {
            return JsonSerializer.Deserialize<EncryptedVault>(stream, Options)
                ?? throw new InvalidDataException("Файл резервной копии пуст.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Некорректный JSON или повреждённая резервная копия.", error);
        }
    }

    public static void Write(string path, EncryptedVault content)
    {
        var destination = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(destination), ".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Для резервной копии выберите файл с расширением .json.");
        }

        // Временный файл рядом с целевым позволяет заменить копию одним переименованием.
        var directory = Path.GetDirectoryName(destination)!;
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, content, Options);
                ValidateSize(stream);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void ValidateSize(FileStream stream)
    {
        if (stream.Length > MaximumFileSize)
        {
            throw new InvalidDataException("Размер резервной копии превышает 64 МБ.");
        }
    }
}
