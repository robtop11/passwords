using System.IO;
using System.Security.Cryptography;
using PasswordManager.Storage;

namespace PasswordManager.Services;

// Шифрует содержимое хранилища в течение одного сеанса.
internal sealed partial class VaultCipher : IDisposable
{
    internal const int LegacyVersion = 1;
    private const int FormatVersion = 2;
    private const int Pbkdf2Iterations = 600_000;
    private const int KeySize = 32;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static ReadOnlySpan<byte> FormatContext => "PasswordManager.Vault.v2"u8;
    private static ReadOnlySpan<byte> LegacyContext => "PasswordManager.Vault.v1"u8;

    private readonly byte[] _salt;
    private readonly AesGcm _aes;

    private VaultCipher(ReadOnlySpan<char> masterPassword, byte[] salt)
    {
        _salt = salt;
        Span<byte> key = stackalloc byte[KeySize];
        try
        {
            // PBKDF2 вычисляет ключ из мастер-пароля и соли. При входе берём ту же соль из базы.
            Rfc2898DeriveBytes.Pbkdf2(masterPassword, salt, key, Pbkdf2Iterations, HashAlgorithmName.SHA256);
            _aes = new AesGcm(key, TagSize);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public static VaultCipher Create(ReadOnlySpan<char> masterPassword)
    {
        if (masterPassword.IsEmpty)
        {
            throw new ArgumentException("Введите мастер-пароль.", nameof(masterPassword));
        }

        return new VaultCipher(masterPassword, RandomNumberGenerator.GetBytes(SaltSize));
    }

    // Проверяет мастер-пароль и возвращает расшифрованные данные и шифр для текущего сеанса.
    // Вызывающий код освобождает шифр и очищает массив данных после использования.
    // InvalidDataException — Версия или структура хранилища некорректна.
    // AuthenticationTagMismatchException — Пароль неверен или данные повреждены.
    public static (VaultCipher Cipher, byte[] Plaintext) Unlock(ReadOnlySpan<char> masterPassword, EncryptedVault content)
    {
        if (content is not
            {
                FormatVersion: LegacyVersion or FormatVersion, Salt.Length: SaltSize, Nonce.Length: NonceSize,
                Tag.Length: TagSize, Ciphertext: not null
            })
        {
            throw new InvalidDataException("Версия хранилища не поддерживается или его формат повреждён.");
        }

        var plaintext = new byte[content.Ciphertext.Length];
        var cipher = new VaultCipher(masterPassword, (byte[])content.Salt.Clone());
        try
        {
            var context = content.FormatVersion == LegacyVersion ? LegacyContext : FormatContext;
            // Здесь AES-GCM проверяет тег. При неверном ключе или повреждении данных метод выбросит исключение.
            cipher._aes.Decrypt(content.Nonce, content.Ciphertext, content.Tag, plaintext, context);
            return (cipher, plaintext);
        }
        catch
        {
            CryptographicOperations.ZeroMemory(plaintext);
            cipher.Dispose();
            throw;
        }
    }

    public EncryptedVault Encrypt(ReadOnlySpan<byte> plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];
        _aes.Encrypt(nonce, plaintext, ciphertext, tag, FormatContext);
        return new EncryptedVault(FormatVersion, (byte[])_salt.Clone(), nonce, tag, ciphertext);
    }

    public void Dispose() => _aes.Dispose();
}
