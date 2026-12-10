using Microsoft.EntityFrameworkCore;

namespace ERFWeb.Infrastructure.MdmpiApp;

/// <summary>
/// MDMPI.App's Collection tables in mdmpi_app_db, read-only. ERFWeb owns none of this schema: only the columns
/// the erfweb_reader role may read are mapped (<c>Database/mdmpi_app/001_erfweb_reader.sql</c>), and nothing is
/// ever saved. MDMPI.App names columns in lower case without underscores.
/// </summary>
public sealed class MdmpiAppDbContext(DbContextOptions<MdmpiAppDbContext> options) : DbContext(options)
{
    public DbSet<CollectionEngagement> Engagements => Set<CollectionEngagement>();
    public DbSet<CollectionDeposit> Deposits => Set<CollectionDeposit>();
    public DbSet<CollectionActivity> Activities => Set<CollectionActivity>();
    public DbSet<CollectionClient> Clients => Set<CollectionClient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CollectionEngagement>(e =>
        {
            e.ToTable("a_tblcollectionengagement");
            e.HasKey(x => x.EngagementId);
        });
        modelBuilder.Entity<CollectionDeposit>(e =>
        {
            e.ToTable("a_tblcollectiondeposit");
            e.HasKey(x => x.DepositId);
        });
        modelBuilder.Entity<CollectionActivity>(e =>
        {
            e.ToTable("a_tblcollectionactivity");
            e.HasKey(x => x.ActivityId);
        });
        modelBuilder.Entity<CollectionClient>(e =>
        {
            e.ToTable("a_tblcollectionclient");
            e.HasKey(x => x.ClientCode);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("mdmpi_app_db is read-only for ERFWeb.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("mdmpi_app_db is read-only for ERFWeb.");
}

public sealed class CollectionEngagement
{
    public long EngagementId { get; set; }
    public string? EngagementDate { get; set; }
    public string? CollectorCode { get; set; }
    public string? CollectorName { get; set; }
    public string? ActivityType { get; set; }
    public string? Status { get; set; }
    public string? PurposeOfVisit { get; set; }
    public decimal? AmountCollected { get; set; }
    public string? ClientCode { get; set; }
}

public sealed class CollectionDeposit
{
    public long DepositId { get; set; }
    public string? DepositDate { get; set; }
    public string? CollectorCode { get; set; }
    public string? BankName { get; set; }
    public decimal TotalAmount { get; set; }
    public string? ClientCode { get; set; }
}

public sealed class CollectionActivity
{
    public long ActivityId { get; set; }
    public string? ActivityDate { get; set; }
    public string? CollectorCode { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string ClientCode { get; set; } = string.Empty;
}

public sealed class CollectionClient
{
    public string ClientCode { get; set; } = string.Empty;
    public string? ClientName { get; set; }
    public string? Area { get; set; }
}
