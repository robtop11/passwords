using System.Security.Cryptography;
using System.Text;
using PasswordManager.Services;
using PasswordManager.Storage;
using Xunit;

namespace PasswordManager.Tests;

public class VaultCipherTests
{
    private const string MasterPassword = "test-master-password";
    private static readonly byte[] TestData = Encoding.UTF8.GetBytes("Учебная почта — student@example.org");

    [Fact(DisplayName = "Шифротекст отличается от исходных данных и сохраняет их длину")]
    public void Encrypt_ReturnsDifferentBytesOfSameLength()
    {
        var encrypted = EncryptTestData();

        Assert.Equal(TestData.Length, encrypted.Ciphertext.Length);
        Assert.NotEqual(TestData, encrypted.Ciphertext);
    }

    [Fact(DisplayName = "Верный мастер-пароль позволяет восстановить исходные данные")]
    public void Unlock_CorrectPassword_RestoresOriginalData()
    {
        var encrypted = EncryptTestData();

        var result = VaultCipher.Unlock(MasterPassword, encrypted);
        using var cipher = result.Cipher;
        try
        {
            Assert.Equal(TestData, result.Plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(result.Plaintext);
        }
    }

    [Fact(DisplayName = "Хранилище не открывается с неверным мастер-паролем")]
    public void Unlock_WrongPassword_RejectsAccess()
    {
        var encrypted = EncryptTestData();

        Assert.Throws<AuthenticationTagMismatchException>(() =>
            VaultCipher.Unlock("incorrect-test-password", encrypted));
    }

    [Fact(DisplayName = "Хранилище не открывается после изменения одного байта шифротекста")]
    public void Unlock_ModifiedCiphertext_RejectsDamagedData()
    {
        var encrypted = EncryptTestData();
        encrypted.Ciphertext[0] ^= 1;

        Assert.Throws<AuthenticationTagMismatchException>(() =>
            VaultCipher.Unlock(MasterPassword, encrypted));
    }

    private static EncryptedVault EncryptTestData()
    {
        using var cipher = VaultCipher.Create(MasterPassword);
        return cipher.Encrypt(TestData);
    }
}
