
namespace PasswordManager.Models;

/// <summary>Учётные данные после расшифровки в памяти приложения.</summary>
public sealed record VaultEntry(Guid Id, string Service, string Login, string Password, string Url, string Notes);
