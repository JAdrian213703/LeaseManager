using LeaseManager.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Data;

public class LeaseManagerDbContext : DbContext
{
    public LeaseManagerDbContext(
        DbContextOptions<LeaseManagerDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<LeaseContract> LeaseContracts =>
        Set<LeaseContract>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUsers(modelBuilder);
        ConfigureClients(modelBuilder);
        ConfigureLeaseContracts(modelBuilder);
    }

    // ==========================================
    // USERS
    // ==========================================

    private static void ConfigureUsers(
        ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();

        entity.ToTable("Users", table =>
        {
            table.HasCheckConstraint(
                "CK_Users_Role",
                "[Role] IN ('User', 'Admin')");
        });

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Id)
            .UseIdentityColumn();

        entity.Property(x => x.Username)
            .IsRequired()
            .HasMaxLength(50);

        entity.HasIndex(x => x.Username)
            .IsUnique()
            .HasDatabaseName("UX_Users_Username");

        entity.Property(x => x.PasswordHash)
            .IsRequired()
            .HasMaxLength(500);

        entity.Property(x => x.Role)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        entity.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");
    }

    // ==========================================
    // CLIENTS
    // ==========================================

    private static void ConfigureClients(
        ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Client>();

        entity.ToTable("Clients", table =>
        {
            table.HasCheckConstraint(
                "CK_Clients_NIP",
                "LEN([NIP]) = 10 AND [NIP] NOT LIKE '%[^0-9]%'");

            table.HasCheckConstraint(
                "CK_Clients_Name",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Id)
            .UseIdentityColumn();

        entity.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        entity.Property(x => x.NIP)
            .IsRequired()
            .IsUnicode(false)
            .HasMaxLength(10);

        entity.HasIndex(x => x.NIP)
            .IsUnique()
            .HasDatabaseName("UX_Clients_NIP");

        entity.Property(x => x.City)
            .IsRequired()
            .HasMaxLength(100);

        entity.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(254);

        entity.Property(x => x.Phone)
            .IsRequired()
            .HasMaxLength(20);

        entity.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.RowVersion)
            .IsRowVersion();
    }

    // ==========================================
    // LEASE CONTRACTS
    // ==========================================

    private static void ConfigureLeaseContracts(
        ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<LeaseContract>();

        entity.ToTable("LeaseContracts", table =>
        {
            table.HasCheckConstraint(
                "CK_LeaseContracts_Name",
                "LEN(LTRIM(RTRIM([Name]))) > 0");

            table.HasCheckConstraint(
                "CK_LeaseContracts_NetValue",
                "[NetValue] > 0");

            table.HasCheckConstraint(
                "CK_LeaseContracts_InitialPayment",
                "[InitialPaymentPercent] BETWEEN 0 AND 100");

            table.HasCheckConstraint(
                "CK_LeaseContracts_ResidualValue",
                "[ResidualValuePercent] BETWEEN 0 AND 100");

            table.HasCheckConstraint(
                "CK_LeaseContracts_Dates",
                "[EndDate] > [StartDate]");

            table.HasCheckConstraint(
                "CK_LeaseContracts_Status",
                "[Status] IN ('Draft', 'Signed', 'Active', 'Completed')");
        });

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Id)
            .UseIdentityColumn();

        entity.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(50);

        entity.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("UX_LeaseContracts_Name");

        entity.Property(x => x.AssetName)
            .IsRequired()
            .HasMaxLength(200);

        entity.Property(x => x.NetValue)
            .IsRequired()
            .HasPrecision(18, 2);

        entity.Property(x => x.InitialPaymentPercent)
            .IsRequired()
            .HasPrecision(5, 2);

        entity.Property(x => x.ResidualValuePercent)
            .IsRequired()
            .HasPrecision(5, 2);

        entity.Property(x => x.StartDate)
            .IsRequired()
            .HasColumnType("date");

        entity.Property(x => x.EndDate)
            .IsRequired()
            .HasColumnType("date");

        entity.Property(x => x.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(30);

        entity.Property(x => x.Description)
            .HasMaxLength(1000);

        entity.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.RowVersion)
            .IsRowVersion();

        // Relacja Clients -> LeaseContracts

        entity.HasOne(x => x.Client)
            .WithMany(x => x.LeaseContracts)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relacja Users -> LeaseContracts

        entity.HasOne(x => x.CreatedBy)
            .WithMany(x => x.CreatedContracts)
            .HasForeignKey(x => x.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Indeksy dodatkowe

        entity.HasIndex(x => x.Status)
            .HasDatabaseName("IX_LeaseContracts_Status");

        entity.HasIndex(x => x.StartDate)
            .HasDatabaseName("IX_LeaseContracts_StartDate");

        entity.HasIndex(x => x.EndDate)
            .HasDatabaseName("IX_LeaseContracts_EndDate");
    }
}