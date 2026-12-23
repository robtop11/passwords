
namespace PasswordManager.Storage;

// Версионированное содержимое хранилища, подготовленное криптографическим слоем.
internal sealed record EncryptedVault(int FormatVersion, byte[] Salt, byte[] Nonce, byte[] Tag, byte[] Ciphertext);

// Сохранённое содержимое и его ревизия для проверки конкурирующих записей.
internal sealed record VaultSnapshot(long Revision, EncryptedVault Content);
