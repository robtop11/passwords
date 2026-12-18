
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PasswordManager.Storage;

internal sealed class VaultRepository(string databasePath)
{
    private readonly string _databasePath = Path.GetFullPath(databasePath);

    public bool Exists()
    {
        try
        {
            File.GetAttributes(_databasePath);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Возвращает null при отсутствии файла. Ошибки доступа и формата передаются вызывающему коду.</summary>
    public VaultSnapshot? Read()
    {
        if (!Exists())
        {
            return null;
        }

        using var db = new VaultDbContext(_databasePath, SqliteOpenMode.ReadWrite);
        var row = db.Vaults.AsNoTracking().SingleOrDefault()
            ?? throw new InvalidDataException("В базе данных отсутствует хранилище.");
        return row.ToSnapshot();
    }

    /// <summary>Создаёт хранилище. Готовый файл публикуется без перезаписи существующей базы.</summary>
    public VaultSnapshot Create(EncryptedVault content)
    {
        var snapshot = new VaultSnapshot(0, content);
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        var temporaryPath = _databasePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var db = new VaultDbContext(temporaryPath, SqliteOpenMode.ReadWriteCreate))
            {
                db.Database.EnsureCreated();
                db.Vaults.Add(VaultRow.FromSnapshot(snapshot));
                db.SaveChanges();
            }
            File.Move(temporaryPath, _databasePath);
            return snapshot;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>Сохраняет содержимое при совпадении ревизии со считанным состоянием.</summary>
    public VaultSnapshot Update(long expectedRevision, EncryptedVault content)
    {
        var next = new VaultSnapshot(checked(expectedRevision + 1), content);
        using var db = new VaultDbContext(_databasePath, SqliteOpenMode.ReadWrite);
        var row = db.Update(VaultRow.FromSnapshot(next));
        row.Property(value => value.Revision).OriginalValue = expectedRevision;
        row.Property(value => value.Revision).IsModified = true;
        db.SaveChanges();
        return next;
    }
}
