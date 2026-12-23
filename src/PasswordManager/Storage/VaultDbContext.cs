
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PasswordManager.Storage;

internal sealed class VaultDbContext(string databasePath, SqliteOpenMode mode) : DbContext
{
    internal DbSet<VaultRow> Vaults => Set<VaultRow>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = mode,
            Pooling = false,
            DefaultTimeout = 5
        };
        optionsBuilder.UseSqlite(connectionString.ToString());
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var vault = modelBuilder.Entity<VaultRow>();
        vault.ToTable("Vault", table => table.HasCheckConstraint("CK_Vault_Singleton", "Id = 1"));
        vault.Property(row => row.Id).ValueGeneratedNever();
        // EF Core сверяет эти поля при сохранении, чтобы одно окно не затёрло правки другого.
        vault.Property(row => row.Revision).IsConcurrencyToken();
        vault.Property(row => row.FormatVersion).IsConcurrencyToken();
        vault.Property(row => row.Salt).IsConcurrencyToken();
        vault.Property(row => row.Nonce).IsConcurrencyToken();
        vault.Property(row => row.Tag).IsConcurrencyToken();
        vault.Property(row => row.Ciphertext).IsConcurrencyToken();
    }
}

internal sealed class VaultRow
{
    public int Id { get; set; }
    public long Revision { get; set; }
    public int FormatVersion { get; set; }
    public byte[] Salt { get; set; } = [];
    public byte[] Nonce { get; set; } = [];
    public byte[] Tag { get; set; } = [];
    public byte[] Ciphertext { get; set; } = [];

    public VaultSnapshot ToSnapshot() =>
        new(Revision, new EncryptedVault(FormatVersion, Salt, Nonce, Tag, Ciphertext));

    public static VaultRow FromSnapshot(VaultSnapshot snapshot) => new()
    {
        Id = 1,
        Revision = snapshot.Revision,
        FormatVersion = snapshot.Content.FormatVersion,
        Salt = snapshot.Content.Salt,
        Nonce = snapshot.Content.Nonce,
        Tag = snapshot.Content.Tag,
        Ciphertext = snapshot.Content.Ciphertext
    };
}
