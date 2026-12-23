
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

    public VaultSnapshot? Read()
    {
        if (!Exists())
        {
            return null;
        }

        using var db = new VaultDbContext(_databasePath, SqliteOpenMode.ReadWrite);
        try
        {
            var row = db.Vaults.AsNoTracking().SingleOrDefault();
            if (row is not { Id: 1, Revision: >= 0 })
            {
                throw new InvalidDataException("В базе данных отсутствует корректная запись хранилища.");
            }
            return row.ToSnapshot();
        }
        catch (Exception error) when (error is InvalidOperationException or InvalidCastException
            or FormatException or OverflowException)
        {
            throw new InvalidDataException("Структура базы данных повреждена.", error);
        }
    }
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

    public VaultSnapshot Update(VaultSnapshot previous, EncryptedVault content)
    {
        if (previous.Revision == long.MaxValue)
        {
            throw new InvalidDataException("Исчерпан диапазон номеров ревизий. Сохраните резервную копию.");
        }
        var next = new VaultSnapshot(previous.Revision + 1, content);
        using var db = new VaultDbContext(_databasePath, SqliteOpenMode.ReadWrite);
        // Attach задаёт исходные значения для проверки конфликта. SetValues задаёт новые значения.
        var row = db.Attach(VaultRow.FromSnapshot(previous));
        row.CurrentValues.SetValues(VaultRow.FromSnapshot(next));
        db.SaveChanges();
        return next;
    }
}
