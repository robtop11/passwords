using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Controls;

namespace PasswordManager.Views;

// Передаёт пароль в модель представления без создания строки.
internal sealed class PasswordInput : IDisposable
{
    private readonly char[] _characters;

    public PasswordInput(PasswordBox box, bool clear = true)
    {
        using var password = box.SecurePassword;
        if (clear)
        {
            box.Clear();
        }
        _characters = new char[password.Length];
        var pointer = Marshal.SecureStringToGlobalAllocUnicode(password);
        try
        {
            Marshal.Copy(pointer, _characters, 0, _characters.Length);
        }
        finally
        {
            Marshal.ZeroFreeGlobalAllocUnicode(pointer);
        }
    }

    public ReadOnlySpan<char> Value => _characters;

    public void Dispose() => CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(_characters.AsSpan()));
}
