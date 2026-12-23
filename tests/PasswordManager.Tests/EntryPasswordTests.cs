using System.Security.Cryptography;
using System.Text.Json;
using PasswordManager.Models;
using PasswordManager.Services;
using PasswordManager.Storage;
using PasswordManager.ViewModels;
using Xunit;

namespace PasswordManager.Tests;

public sealed class EntryPasswordTests : IDisposable
{
    private const string Master = "Example-Master-001";
    private const string NewMaster = "Example-Master-002";
    private const string Secret = "  Пароль 🔑 <&>  ";
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("PasswordManagerTests-");
    private readonly VaultRepository _repository;
    private readonly VaultSession _session;

    public EntryPasswordTests()
    {
        _repository = new VaultRepository(Path.Combine(_folder.FullName, "test.db"));
        _session = new VaultSession(_repository);
    }

    [Fact(DisplayName = "После входа пароль защищён даже внутри расшифрованного JSON")]
    public void Unlock_LeavesEntryPasswordEncrypted()
    {
        CreateEntry();
        var snapshot = _repository.Read()!;
        Assert.Equal(2, snapshot.Content.FormatVersion);
        var (cipher, bytes) = VaultCipher.Unlock(Master, snapshot.Content);
        using (cipher)
        {
            try
            {
                using var json = JsonDocument.Parse(bytes);
                var record = json.RootElement.GetProperty("Entries")[0];
                Assert.Equal("Почта", record.GetProperty("Service").GetString());
                Assert.Equal(JsonValueKind.Object, record.GetProperty("Password").ValueKind);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
        }

        _session.Lock();
        _session.Unlock(Master);
        var entry = Assert.Single(_session.Entries);
        Assert.IsType<EncryptedValue>(entry.Password);
        Assert.Equal(Secret, _session.RevealPassword(entry.Id, entry.Password));
        _session.Lock();
        Assert.Throws<InvalidOperationException>(() => _session.RevealPassword(entry.Id, entry.Password));
    }

    [Fact(DisplayName = "Поиск и изменение заметки сохраняют шифротекст, копирование выдаёт выбранный пароль")]
    public void SearchAndEdit_KeepCiphertextUntilExplicitCopy()
    {
        var entry = CreateEntry();
        var editor = new EntryEditorViewModel(_session, entry, _ => { }) { Notes = "Обновлено" };
        Assert.True(editor.Save());
        Assert.Same(entry.Password, Assert.Single(_session.Entries).Password);

        // Тестовый обработчик складывает копии в список, поэтому системный буфер остаётся нетронутым.
        var copies = new List<(string, int)>();
        var list = new VaultViewModel(_session, (text, seconds) => copies.Add((text, seconds)), _ => { });
        list.SearchText = "почт";
        list.SelectedEntry = Assert.Single(list.Entries);
        Assert.Empty(copies);
        list.CopyPasswordCommand.Execute(null);
        Assert.Equal((Secret, 30), Assert.Single(copies));
        Assert.Same(entry.Password, list.SelectedEntry.Password);
    }

    [Fact(DisplayName = "Замена, отмена и повторное открытие карточки не теряют пароль")]
    public void Editor_ProtectsChangesAndHonorsCancellation()
    {
        var entry = CreateEntry();
        var editor = new EntryEditorViewModel(_session, entry, _ => { });
        Assert.True(editor.SetPassword("Отменённое изменение"));
        editor.CancelCommand.Execute(null);
        editor = new EntryEditorViewModel(_session, Assert.Single(_session.Entries), _ => { });
        Assert.Equal(Secret, editor.RevealPassword());
        Assert.True(editor.SetPassword(""));
        Assert.False(editor.Save());
        Assert.True(editor.SetPassword("Новый пароль"));
        Assert.True(editor.Save());
        _session.Lock();
        _session.Unlock(Master);
        var changed = Assert.Single(_session.Entries);
        Assert.Equal(entry.Id, changed.Id);
        Assert.Equal("Новый пароль", _session.RevealPassword(changed.Id, changed.Password));
    }

    [Fact(DisplayName = "Пароль привязан к своей записи, изменение зашифрованного поля обнаруживается")]
    public void EntryPassword_VerifiesIdAndTag()
    {
        var entry = CreateEntry();
        Assert.Throws<AuthenticationTagMismatchException>(() =>
            _session.RevealPassword(Guid.NewGuid(), entry.Password));
        var damaged = entry.Password with { Tag = (byte[])entry.Password.Tag.Clone() };
        damaged.Tag[0] ^= 1;
        Assert.Throws<AuthenticationTagMismatchException>(() => _session.RevealPassword(entry.Id, damaged));
        Assert.Equal(Secret, _session.RevealPassword(entry.Id, entry.Password));
    }

    [Fact(DisplayName = "Смена мастер-пароля и импорт старой копии сохраняют пароль записи")]
    public void ChangePasswordAndRestore_KeepCurrentMasterPassword()
    {
        var entry = CreateEntry();
        var backup = Path.Combine(_folder.FullName, "backup.json");
        _session.ExportBackup(backup);
        _session.ChangePassword(Master, NewMaster);
        _session.Lock();
        Assert.Throws<AuthenticationTagMismatchException>(() => _session.Unlock(Master));
        _session.Unlock(NewMaster);
        var persisted = Assert.Single(_session.Entries);
        Assert.Equal(entry.Password.Ciphertext, persisted.Password.Ciphertext);
        Assert.Equal(Secret, _session.RevealPassword(persisted.Id, persisted.Password));

        _session.Delete(entry.Id);
        Assert.False(_session.ImportBackup(backup, Master, _ => false));
        Assert.Empty(_session.Entries);
        Assert.True(_session.ImportBackup(backup, Master, count => count == 1));
        _session.Lock();
        _session.Unlock(NewMaster);
        var restored = Assert.Single(_session.Entries);
        Assert.Equal(Secret, _session.RevealPassword(restored.Id, restored.Password));
    }

    [Theory(DisplayName = "Перенос старой базы и копии в новый формат без изменения пароля")]
    [InlineData(true)]
    [InlineData(false)]
    public void LegacyVault_UpgradesOnlyOnWrite(bool arrayOnly)
    {
        var legacy = LegacySnapshot(arrayOnly);
        _repository.Create(legacy);
        _session.Unlock(Master);
        Assert.Equal(1, _repository.Read()!.Content.FormatVersion);
        var entry = Assert.Single(_session.Entries);
        Assert.Equal(Secret, _session.RevealPassword(entry.Id, entry.Password));
        Assert.Equal(arrayOnly ? 30 : 15, _session.Preferences.ClipboardSeconds);
        _session.Update(entry with { Notes = "Сохранено" });
        Assert.Equal(2, _repository.Read()!.Content.FormatVersion);
        _session.Lock();
        _session.Unlock(Master);
        var saved = Assert.Single(_session.Entries);
        Assert.Equal(Secret, _session.RevealPassword(saved.Id, saved.Password));

        var backup = Path.Combine(_folder.FullName, "legacy.json");
        VaultBackup.Write(backup, legacy);
        _session.ChangePassword(Master, NewMaster);
        Assert.True(_session.ImportBackup(backup, Master, _ => true));
        _session.Lock();
        _session.Unlock(NewMaster);
        var restored = Assert.Single(_session.Entries);
        Assert.Equal(Secret, _session.RevealPassword(restored.Id, restored.Password));
        Assert.Empty(restored.Notes);
    }

    private VaultEntry CreateEntry()
    {
        _session.Create(Master);
        var editor = new EntryEditorViewModel(_session, null, _ => { }) { Service = "Почта", Login = "student" };
        Assert.True(editor.SetPassword(Secret));
        Assert.True(editor.Save());
        return Assert.Single(_session.Entries);
    }

    // Данные версии 1 создаются независимо от кода записи новой версии.
    private static EncryptedVault LegacySnapshot(bool arrayOnly)
    {
        var entries = new[] { new { Id = Guid.NewGuid(), Service = "Почта", Login = "student",
            Password = Secret, Url = "", Notes = "" } };
        var bytes = arrayOnly ? JsonSerializer.SerializeToUtf8Bytes(entries) :
            JsonSerializer.SerializeToUtf8Bytes(new { Entries = entries, Preferences = new VaultPreferences(15, PasswordOptions.Default) });
        var salt = RandomNumberGenerator.GetBytes(16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var key = Rfc2898DeriveBytes.Pbkdf2(Master, salt, 600_000, HashAlgorithmName.SHA256, 32);
        try
        {
            using var aes = new AesGcm(key, 16);
            var result = new EncryptedVault(1, salt, nonce, new byte[16], new byte[bytes.Length]);
            aes.Encrypt(nonce, bytes, result.Ciphertext, result.Tag, "PasswordManager.Vault.v1"u8);
            return result;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public void Dispose()
    {
        _session.Dispose();
        _folder.Delete(recursive: true);
    }
}
