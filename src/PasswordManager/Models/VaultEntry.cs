namespace PasswordManager.Models;

// В открытом сеансе пароль остаётся зашифрованным.
public sealed record VaultEntry(Guid Id, string Service, string Login, EncryptedValue Password, string Url, string Notes);

public sealed record EncryptedValue(byte[] Nonce, byte[] Tag, byte[] Ciphertext)
{
    internal bool IsValid() => Nonce is { Length: 12 } && Tag is { Length: 16 } && Ciphertext is { Length: > 0 };
}
