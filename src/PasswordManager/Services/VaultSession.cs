
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using PasswordManager.Models;
using PasswordManager.Storage;

namespace PasswordManager.Services;

internal sealed class VaultSession(VaultRepository repository) : IDisposable
{
    private VaultCipher? _cipher;
    private VaultEntry[] _entries = [];
    private long _revision;

    public bool IsOpen => _cipher is not null;
    public IReadOnlyList<VaultEntry> Entries => _entries;

    public bool Exists() => repository.Exists();

    public void Create(ReadOnlySpan<char> password)
    {
        EnsureClosed();
        var cipher = VaultCipher.Create(password);
        try
        {
            var snapshot = repository.Create(EncryptEntries(cipher, []));
            _revision = snapshot.Revision;
            _cipher = cipher;
        }
        catch
        {
            cipher.Dispose();
            throw;
        }
    }

    public void Unlock(ReadOnlySpan<char> password)
    {
        EnsureClosed();
        var snapshot = repository.Read() ?? throw new FileNotFoundException("Хранилище не найдено.");
        var (cipher, plaintext) = VaultCipher.Unlock(password, snapshot.Content);
        try
        {
            var entries = JsonSerializer.Deserialize<VaultEntry[]>(plaintext);
            if (entries is null || entries.Any(entry => !IsValid(entry)) ||
                entries.Select(entry => entry.Id).Distinct().Count() != entries.Length)
            {
                throw new InvalidDataException("Содержимое хранилища повреждено.");
            }

            _entries = entries;
            _revision = snapshot.Revision;
            _cipher = cipher;
        }
        catch
        {
            cipher.Dispose();
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public void Add(VaultEntry entry)
    {
        ValidateEntry(entry);
        if (_entries.Any(existing => existing.Id == entry.Id))
        {
            throw new ArgumentException("Запись с таким идентификатором уже существует.");
        }

        Save([.. _entries, entry]);
    }

    public void Update(VaultEntry entry)
    {
        ValidateEntry(entry);
        var index = FindEntryIndex(entry.Id);
        var updated = (VaultEntry[])_entries.Clone();
        updated[index] = entry;
        Save(updated);
    }

    public void Delete(Guid id)
    {
        FindEntryIndex(id);
        Save(_entries.Where(entry => entry.Id != id).ToArray());
    }

    public void Lock()
    {
        _cipher?.Dispose();
        _cipher = null;
        _entries = [];
        _revision = 0;
    }

    public void Dispose() => Lock();

    private void Save(VaultEntry[] entries)
    {
        var cipher = _cipher ?? throw new InvalidOperationException("Сначала откройте хранилище.");
        var snapshot = repository.Update(_revision, EncryptEntries(cipher, entries));
        _revision = snapshot.Revision;
        _entries = entries;
    }

    private void EnsureClosed()
    {
        if (IsOpen)
        {
            throw new InvalidOperationException("Хранилище уже открыто.");
        }
    }

    private int FindEntryIndex(Guid id)
    {
        var index = Array.FindIndex(_entries, entry => entry.Id == id);
        return index >= 0 ? index : throw new ArgumentException("Запись не найдена.");
    }

    private static void ValidateEntry(VaultEntry entry)
    {
        if (!IsValid(entry))
        {
            throw new ArgumentException("Заполните название сервиса, логин и пароль.");
        }
    }

    private static bool IsValid(VaultEntry? entry) =>
        entry is not null && entry.Id != Guid.Empty && !string.IsNullOrWhiteSpace(entry.Service) &&
        !string.IsNullOrWhiteSpace(entry.Login) && !string.IsNullOrEmpty(entry.Password) &&
        entry.Url is not null && entry.Notes is not null;

    private static EncryptedVault EncryptEntries(VaultCipher cipher, VaultEntry[] entries)
    {
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(entries);
        try
        {
            return cipher.Encrypt(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
