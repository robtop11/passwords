using System.Security.Cryptography;
using System.Text;
using PasswordManager.Models;

namespace PasswordManager.Services;

internal sealed partial class VaultCipher
{
    // Ключ паролей хранится только в зашифрованном виде. При переносе хранилища
    // под другой мастер-пароль достаточно заново защитить этот ключ.
    private static ReadOnlySpan<byte> KeyContext => "PasswordManager.EntryKey.v2"u8;

    public EncryptedValue CreatePasswordKey()
    {
        Span<byte> key = stackalloc byte[KeySize];
        try
        {
            RandomNumberGenerator.Fill(key);
            return Seal(_aes, key, KeyContext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public EncryptedValue RewrapPasswordKey(EncryptedValue wrapped, VaultCipher destination)
    {
        Span<byte> key = stackalloc byte[KeySize];
        try
        {
            _aes.Decrypt(wrapped.Nonce, wrapped.Ciphertext, wrapped.Tag, key, KeyContext);
            return Seal(destination._aes, key, KeyContext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private AesGcm OpenPasswordKey(EncryptedValue wrapped)
    {
        Span<byte> key = stackalloc byte[KeySize];
        try
        {
            _aes.Decrypt(wrapped.Nonce, wrapped.Ciphertext, wrapped.Tag, key, KeyContext);
            return new AesGcm(key, TagSize);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    // Сначала шифруем пароль записи. Позже VaultSession зашифрует всё хранилище целиком.
    public EncryptedValue ProtectPassword(EncryptedValue wrapped, Guid id, ReadOnlySpan<char> password)
    {
        if (password.IsEmpty)
        {
            throw new ArgumentException("Введите пароль записи.");
        }

        using var aes = OpenPasswordKey(wrapped);
        var bytes = new byte[Encoding.UTF8.GetByteCount(password)];
        try
        {
            Encoding.UTF8.GetBytes(password, bytes);
            return Seal(aes, bytes, id.ToByteArray());
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    // При показе или копировании расшифровываем только пароль выбранной записи.
    public string RevealPassword(EncryptedValue wrapped, Guid id, EncryptedValue password)
    {
        using var aes = OpenPasswordKey(wrapped);
        var bytes = new byte[password.Ciphertext.Length];
        try
        {
            // Идентификатор участвует в проверке тега и связывает пароль с записью.
            aes.Decrypt(password.Nonce, password.Ciphertext, password.Tag, bytes, id.ToByteArray());
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static EncryptedValue Seal(AesGcm aes, ReadOnlySpan<byte> bytes, ReadOnlySpan<byte> context)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var ciphertext = new byte[bytes.Length];
        aes.Encrypt(nonce, bytes, ciphertext, tag, context);
        return new EncryptedValue(nonce, tag, ciphertext);
    }
}
