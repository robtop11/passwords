using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using PasswordManager.Models;

namespace PasswordManager.Services;

// Читает оба варианта версии 1. В сеанс попадают только защищённые пароли.
internal static class LegacyVaultReader
{
    internal static VaultContent Read(byte[] plaintext, VaultCipher cipher)
    {
        using var document = JsonDocument.Parse(plaintext);
        var entries = document.RootElement;
        var preferences = VaultPreferences.Default;
        if (entries.ValueKind == JsonValueKind.Object)
        {
            if (!entries.TryGetProperty("Preferences", out var settings) ||
                !entries.TryGetProperty("Entries", out var items))
            {
                throw new JsonException();
            }
            preferences = settings.Deserialize<VaultPreferences>() ?? throw new JsonException();
            entries = items;
        }
        if (entries.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException();
        }

        var key = cipher.CreatePasswordKey();
        var converter = new PasswordConverter(cipher, key);
        var options = new JsonSerializerOptions { Converters = { converter } };
        var result = new List<VaultEntry>();
        foreach (var item in entries.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("Id", out var id) ||
                id.ValueKind != JsonValueKind.String || !id.TryGetGuid(out var entryId))
            {
                throw new JsonException();
            }

            converter.EntryId = entryId;
            result.Add(item.Deserialize<VaultEntry>(options) ?? throw new JsonException());
        }
        return new VaultContent(result.ToArray(), preferences, key);
    }

    // Не создаём постоянную string для пароля старого формата.
    private sealed class PasswordConverter(VaultCipher cipher, EncryptedValue key) : JsonConverter<EncryptedValue>
    {
        public Guid EntryId { get; set; }

        public override EncryptedValue Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException();
            }
            var chars = new char[reader.ValueSpan.Length];
            try
            {
                int length = reader.CopyString(chars);
                return cipher.ProtectPassword(key, EntryId, chars.AsSpan(0, length));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(chars.AsSpan()));
            }
        }

        public override void Write(Utf8JsonWriter writer, EncryptedValue value, JsonSerializerOptions options) =>
            throw new NotSupportedException();
    }
}
