using IsEmri.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IsEmri.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<AppUser> Users { get; }
    DbSet<BusinessAccount> BusinessAccounts { get; }
    DbSet<CraftsmanProfile> CraftsmanProfiles { get; }
    DbSet<CraftsmanDocument> CraftsmanDocuments { get; }
    DbSet<CraftsmanCategory> CraftsmanCategories { get; }
    DbSet<ServiceCategory> ServiceCategories { get; }
    DbSet<Address> Addresses { get; }
    DbSet<WorkOrder> WorkOrders { get; }
    DbSet<WorkOrderMedia> WorkOrderMedia { get; }
    DbSet<WorkOrderStatusHistory> WorkOrderStatusHistories { get; }
    DbSet<Bid> Bids { get; }
    DbSet<PaymentEscrow> PaymentEscrows { get; }
    DbSet<Payout> Payouts { get; }
    DbSet<ChatThread> ChatThreads { get; }
    DbSet<ChatMessage> ChatMessages { get; }
    DbSet<Review> Reviews { get; }
    DbSet<Dispute> Disputes { get; }
    DbSet<Subscription> Subscriptions { get; }
    DbSet<PlatformSettings> PlatformSettings { get; }
    DbSet<OtpCode> OtpCodes { get; }
    DbSet<PushNotification> PushNotifications { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
