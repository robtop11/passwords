
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using PasswordManager.Models;
using PasswordManager.Storage;

namespace PasswordManager.Services;

internal sealed class VaultSession(VaultRepository repository) : IDisposable
{
    private VaultCipher? _cipher;
    private VaultContent _content = VaultContent.Empty;
    private long _revision;

    public bool IsOpen => _cipher is not null;
    public IReadOnlyList<VaultEntry> Entries => _content.Entries;
    public VaultPreferences Preferences => _content.Preferences;

    public bool Exists() => repository.Exists();

    public void Create(ReadOnlySpan<char> password)
    {
        EnsureClosed();
        var cipher = VaultCipher.Create(password);
        try
        {
            var snapshot = repository.Create(EncryptContent(cipher, VaultContent.Empty));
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
            var content = DeserializeContent(plaintext);
            if (content?.Entries is not { } entries ||
                entries.Any(entry => !IsValid(entry)) ||
                entries.Select(entry => entry.Id).Distinct().Count() != entries.Length ||
                content.Preferences?.IsValid() != true)
            {
                throw new InvalidDataException("Содержимое хранилища повреждено.");
            }

            _content = content;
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
        if (Entries.Any(existing => existing.Id == entry.Id))
        {
            throw new ArgumentException("Запись с таким идентификатором уже существует.");
        }

        Save(_content with { Entries = [.. Entries, entry] });
    }

    public void Update(VaultEntry entry)
    {
        ValidateEntry(entry);
        var index = FindEntryIndex(entry.Id);
        var updated = (VaultEntry[])_content.Entries.Clone();
        updated[index] = entry;
        Save(_content with { Entries = updated });
    }

    public void Delete(Guid id)
    {
        FindEntryIndex(id);
        Save(_content with { Entries = Entries.Where(entry => entry.Id != id).ToArray() });
    }

    public void SavePreferences(VaultPreferences preferences)
    {
        if (!preferences.IsValid())
        {
            throw new ArgumentException("Проверьте параметры генерации и интервал очистки буфера.");
        }
        Save(_content with { Preferences = preferences });
    }

    public void Lock()
    {
        _cipher?.Dispose();
        _cipher = null;
        _content = VaultContent.Empty;
        _revision = 0;
    }

    public void Dispose() => Lock();

    private void Save(VaultContent content)
    {
        var cipher = _cipher ?? throw new InvalidOperationException("Сначала откройте хранилище.");
        var snapshot = repository.Update(_revision, EncryptContent(cipher, content));
        _revision = snapshot.Revision;
        _content = content;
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
        var index = Array.FindIndex(_content.Entries, entry => entry.Id == id);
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

    private static VaultContent? DeserializeContent(ReadOnlySpan<byte> plaintext)
    {
        var reader = new Utf8JsonReader(plaintext);
        // В блоках 4 и 5 хранилище содержало только JSON-массив записей.
        if (reader.Read() && reader.TokenType == JsonTokenType.StartArray)
        {
            var entries = JsonSerializer.Deserialize<VaultEntry[]>(plaintext);
            return entries is null ? null : new VaultContent(entries, VaultPreferences.Default);
        }
        return JsonSerializer.Deserialize<VaultContent>(plaintext);
    }

    private static EncryptedVault EncryptContent(VaultCipher cipher, VaultContent content)
    {
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(content);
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
