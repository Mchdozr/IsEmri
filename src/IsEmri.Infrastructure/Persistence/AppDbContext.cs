using IsEmri.Application.Abstractions;
using IsEmri.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<BusinessAccount> BusinessAccounts => Set<BusinessAccount>();
    public DbSet<CraftsmanProfile> CraftsmanProfiles => Set<CraftsmanProfile>();
    public DbSet<CraftsmanDocument> CraftsmanDocuments => Set<CraftsmanDocument>();
    public DbSet<CraftsmanCategory> CraftsmanCategories => Set<CraftsmanCategory>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderMedia> WorkOrderMedia => Set<WorkOrderMedia>();
    public DbSet<WorkOrderStatusHistory> WorkOrderStatusHistories => Set<WorkOrderStatusHistory>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<PaymentEscrow> PaymentEscrows => Set<PaymentEscrow>();
    public DbSet<Payout> Payouts => Set<Payout>();
    public DbSet<ChatThread> ChatThreads => Set<ChatThread>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<PlatformSettings> PlatformSettings => Set<PlatformSettings>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<PushNotification> PushNotifications => Set<PushNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Phone).IsUnique();
        modelBuilder.Entity<CraftsmanProfile>().HasOne(x => x.User).WithOne(x => x.CraftsmanProfile).HasForeignKey<CraftsmanProfile>(x => x.UserId);
        modelBuilder.Entity<CraftsmanCategory>().HasKey(x => new { x.CraftsmanProfileId, x.ServiceCategoryId });
        modelBuilder.Entity<ServiceCategory>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<WorkOrder>().HasIndex(x => x.PublicCode).IsUnique();
        modelBuilder.Entity<WorkOrder>()
            .HasOne(x => x.Escrow).WithOne(x => x.WorkOrder)
            .HasForeignKey<PaymentEscrow>(x => x.WorkOrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WorkOrder>()
            .HasOne(x => x.ChatThread).WithOne(x => x.WorkOrder)
            .HasForeignKey<ChatThread>(x => x.WorkOrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WorkOrder>()
            .HasOne(x => x.Review).WithOne(x => x.WorkOrder)
            .HasForeignKey<Review>(x => x.WorkOrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WorkOrder>()
            .HasOne(x => x.Dispute).WithOne(x => x.WorkOrder)
            .HasForeignKey<Dispute>(x => x.WorkOrderId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WorkOrderStatusHistory>()
            .HasOne(x => x.WorkOrder).WithMany(x => x.StatusHistory)
            .HasForeignKey(x => x.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<PlatformSettings>().HasData(new PlatformSettings());
    }
}
