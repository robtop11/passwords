
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using PasswordManager.Models;
using PasswordManager.Storage;

namespace PasswordManager.Services;

internal sealed class VaultSession(VaultRepository repository) : IDisposable
{
    public const int MinimumPasswordLength = 12;

    private VaultCipher? _cipher;
    private VaultContent? _content;
    private VaultContent Content => _content ?? throw new InvalidOperationException("Сначала откройте хранилище.");
    private VaultSnapshot? _snapshot;

    public bool IsOpen => _cipher is not null;
    public IReadOnlyList<VaultEntry> Entries => _content?.Entries ?? [];
    public VaultPreferences Preferences => _content?.Preferences ?? VaultPreferences.Default;

    public EncryptedValue ProtectPassword(Guid id, ReadOnlySpan<char> password)
    {
        var key = Content.PasswordKey;
        return _cipher!.ProtectPassword(key, id, password);
    }

    public string RevealPassword(Guid id, EncryptedValue password)
    {
        var key = Content.PasswordKey;
        return _cipher!.RevealPassword(key, id, password);
    }

    public bool Exists() => repository.Exists();

    public void Create(ReadOnlySpan<char> password)
    {
        EnsureClosed();
        ValidateNewPassword(password);
        var cipher = VaultCipher.Create(password);
        try
        {
            var content = new VaultContent([], VaultPreferences.Default, cipher.CreatePasswordKey());
            _snapshot = repository.Create(EncryptContent(cipher, content));
            _content = content;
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
        var (cipher, content) = DecryptContent(password, snapshot.Content);
        _content = content;
        _snapshot = snapshot;
        _cipher = cipher;
    }

    public void ChangePassword(ReadOnlySpan<char> currentPassword, ReadOnlySpan<char> newPassword)
    {
        var snapshot = RequireSnapshot();
        ValidateNewPassword(newPassword);
        if (currentPassword.IsEmpty)
        {
            throw new ArgumentException("Введите текущий мастер-пароль.");
        }

        var (verification, plaintext) = VaultCipher.Unlock(currentPassword, snapshot.Content);
        CryptographicOperations.ZeroMemory(plaintext);
        verification.Dispose();
        if (currentPassword.SequenceEqual(newPassword))
        {
            throw new ArgumentException("Новый мастер-пароль должен отличаться от текущего.");
        }

        var replacement = VaultCipher.Create(newPassword);
        try
        {
            // Сначала фиксируем новую соль и шифртекст одной операцией SQLite.
            var updated = Content with { PasswordKey = _cipher!.RewrapPasswordKey(Content.PasswordKey, replacement) };
            _snapshot = repository.Update(snapshot, EncryptContent(replacement, updated));
            _content = updated;
        }
        catch
        {
            replacement.Dispose();
            throw;
        }

        var previous = _cipher!;
        _cipher = replacement;
        previous.Dispose();
    }

    public void ExportBackup(string path) => VaultBackup.Write(path, RequireSnapshot().Content);

    public bool ImportBackup(string path, ReadOnlySpan<char> password, Func<int, bool> confirmReplacement)
    {
        var snapshot = RequireSnapshot();
        if (password.IsEmpty)
        {
            throw new ArgumentException("Введите мастер-пароль резервной копии.");
        }

        var (backupCipher, content) = DecryptContent(password, VaultBackup.Read(path));
        using (backupCipher)
        {
            // Защищаем ключ из копии текущим ключом сеанса. Пароль входа после импорта остаётся прежним.
            content = content with { PasswordKey = backupCipher.RewrapPasswordKey(content.PasswordKey, _cipher!) };
        }
        if (!confirmReplacement(content.Entries.Length))
        {
            return false;
        }

        // Пока открыто подтверждение, исходный сеанс мог измениться.
        if (!ReferenceEquals(snapshot, _snapshot))
        {
            throw new InvalidDataException("Хранилище изменилось. Повторите импорт.");
        }
        Save(content);
        return true;
    }

    public void Add(VaultEntry entry)
    {
        ValidateEntry(entry);
        if (Entries.Any(existing => existing.Id == entry.Id))
        {
            throw new ArgumentException("Запись с таким идентификатором уже существует.");
        }

        Save(Content with { Entries = [.. Entries, entry] });
    }

    public void Update(VaultEntry entry)
    {
        ValidateEntry(entry);
        var index = FindEntryIndex(entry.Id);
        // Меняем копию массива, чтобы при ошибке записи сохранить прежние данные в памяти.
        var updated = (VaultEntry[])Content.Entries.Clone();
        updated[index] = entry;
        Save(Content with { Entries = updated });
    }

    public void Delete(Guid id)
    {
        FindEntryIndex(id);
        Save(Content with { Entries = Entries.Where(entry => entry.Id != id).ToArray() });
    }

    public void SavePreferences(VaultPreferences preferences)
    {
        if (!preferences.IsValid())
        {
            throw new ArgumentException("Проверьте параметры генерации и интервал очистки буфера.");
        }
        Save(Content with { Preferences = preferences });
    }

    public void Lock()
    {
        _cipher?.Dispose();
        _cipher = null;
        _content = null;
        _snapshot = null;
    }

    public void Dispose() => Lock();

    private void Save(VaultContent content)
    {
        var snapshot = RequireSnapshot();
        // Если Update выбросит исключение, ни снимок, ни содержимое сеанса не изменятся.
        _snapshot = repository.Update(snapshot, EncryptContent(_cipher!, content));
        _content = content;
    }

    private VaultSnapshot RequireSnapshot() =>
        _snapshot ?? throw new InvalidOperationException("Сначала откройте хранилище.");

    private static void ValidateNewPassword(ReadOnlySpan<char> password)
    {
        if (password.Length < MinimumPasswordLength || password.IsWhiteSpace())
        {
            throw new ArgumentException($"Мастер-пароль должен содержать минимум {MinimumPasswordLength} символов.");
        }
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
        var index = Array.FindIndex(Content.Entries, entry => entry.Id == id);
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
        !string.IsNullOrWhiteSpace(entry.Login) && entry.Password?.IsValid() == true &&
        entry.Url is not null && entry.Notes is not null;

    private static (VaultCipher Cipher, VaultContent Content) DecryptContent(
        ReadOnlySpan<char> password, EncryptedVault encrypted)
    {
        var (cipher, plaintext) = VaultCipher.Unlock(password, encrypted);
        try
        {
            var content = encrypted.FormatVersion == VaultCipher.LegacyVersion
                ? LegacyVaultReader.Read(plaintext, cipher)
                : JsonSerializer.Deserialize<VaultContent>(plaintext);
            if (content?.Entries is not { } entries ||
                content.PasswordKey?.IsValid() != true || content.PasswordKey.Ciphertext.Length != 32 ||
                entries.Any(entry => !IsValid(entry)) ||
                entries.Select(entry => entry.Id).Distinct().Count() != entries.Length ||
                content.Preferences?.IsValid() != true)
            {
                throw new InvalidDataException("Содержимое хранилища повреждено.");
            }

            return (cipher, content);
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
