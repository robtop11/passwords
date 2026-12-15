
namespace PasswordManager.Storage;

/// <summary>Версионированное содержимое хранилища, подготовленное криптографическим слоем.</summary>
internal sealed record EncryptedVault(int FormatVersion, byte[] Salt, byte[] Nonce, byte[] Tag, byte[] Ciphertext);

/// <summary>Сохранённое содержимое и его ревизия для проверки конкурирующих записей.</summary>
internal sealed record VaultSnapshot(long Revision, EncryptedVault Content);
