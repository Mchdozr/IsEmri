using IsEmri.Domain.Entities;
using IsEmri.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IsEmri.Infrastructure.Persistence;

public static class SeedData
{
    private static readonly (string Code, string Name, decimal Min, decimal Max)[] Categories =
    [
        ("elektrik", "Elektrik", 400, 2500),
        ("tesisat", "Su tesisatı / tıkanıklık", 500, 3000),
        ("klima", "Klima / kombi", 600, 4000),
        ("boya", "Boya-badana", 800, 8000),
        ("kilit", "Kapı-kilit-otomat", 350, 2000),
        ("beyaz_esya", "Beyaz eşya mini tamir", 400, 2200),
        ("alcipan", "Alçıpan / küçük tadilat", 700, 6000),
        ("montaj", "Montaj (TV, mobilya, raf)", 300, 1800)
    ];

    private static readonly string[] FirstNames =
    [
        "Ahmet", "Mehmet", "Ali", "Mustafa", "Hüseyin", "Hasan", "İbrahim", "Yusuf", "Ömer", "Murat",
        "Emre", "Can", "Burak", "Serkan", "Tolga", "Onur", "Kerem", "Barış", "Cem", "Deniz",
        "Fatih", "Hakan", "İsmail", "Kemal", "Levent", "Metin", "Nihat", "Orhan", "Polat", "Rıza",
        "Salih", "Taner", "Uğur", "Volkan", "Yasin", "Zafer", "Eren", "Gökhan", "Halil", "İlker"
    ];

    public static async Task InitializeAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (await db.ServiceCategories.AnyAsync())
        {
            return;
        }

        var cats = Categories.Select((c, i) => new ServiceCategory
        {
            Id = Guid.Parse($"11111111-1111-1111-1111-{i + 1:D12}"),
            Code = c.Code,
            NameTr = c.Name,
            SuggestedMinPrice = c.Min,
            SuggestedMaxPrice = c.Max,
            SortOrder = i + 1
        }).ToList();
        db.ServiceCategories.AddRange(cats);

        var admin = new AppUser
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Phone = "+905551111111",
            FullName = "IsEmri Admin",
            Role = UserRole.Admin,
            KvkkAccepted = true
        };
        db.Users.Add(admin);

        var customer = new AppUser
        {
            Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Phone = "+905552222222",
            FullName = "Ayşe Müşteri",
            Role = UserRole.Customer,
            KvkkAccepted = true
        };
        db.Users.Add(customer);
        var address = new Address
        {
            Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            UserId = customer.Id,
            Title = "Ev",
            Type = AddressType.Home,
            Line1 = "Caferağa Mah. Moda Cad. No:10",
            District = "Kadıköy",
            City = "İstanbul",
            Latitude = 40.9875,
            Longitude = 29.0255,
            IsDefault = true
        };
        db.Addresses.Add(address);

        var business = new BusinessAccount
        {
            Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            TradeName = "Moda Market Pilot",
            TaxNumber = "1234567890",
            IsPro = true,
            ProUntilUtc = DateTime.UtcNow.AddMonths(1)
        };
        db.BusinessAccounts.Add(business);
        var bizUser = new AppUser
        {
            Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
            Phone = "+905553333333",
            FullName = "Market Yetkili",
            Role = UserRole.Business,
            BusinessAccountId = business.Id,
            KvkkAccepted = true
        };
        db.Users.Add(bizUser);
        db.Addresses.Add(new Address
        {
            BusinessAccountId = business.Id,
            UserId = bizUser.Id,
            Title = "Şube 1",
            Type = AddressType.Market,
            Line1 = "Osmanağa Mah. Söğütlü Çeşme Cad.",
            District = "Kadıköy",
            Latitude = 40.9898,
            Longitude = 29.0281
        });

        var rnd = new Random(42);
        for (var i = 0; i < 40; i++)
        {
            var userId = Guid.Parse($"22222222-2222-2222-2222-{i + 1:D12}");
            var profileId = Guid.Parse($"33333333-3333-3333-3333-{i + 1:D12}");

            var user = new AppUser
            {
                Id = userId,
                Phone = $"+90555{i:D7}",
                FullName = $"{FirstNames[i]} Usta",
                Role = UserRole.Craftsman,
                KvkkAccepted = true
            };
            db.Users.Add(user);

            var cat = cats[i % cats.Count];
            var lat = 40.980 + rnd.NextDouble() * 0.03;
            var lon = 29.020 + rnd.NextDouble() * 0.03;
            var profile = new CraftsmanProfile
            {
                Id = profileId,
                UserId = userId,
                DisplayName = $"{FirstNames[i]} {cat.NameTr.Split(' ')[0]}",
                KycStatus = KycStatus.Approved,
                IsPro = i % 7 == 0,
                ProUntilUtc = i % 7 == 0 ? DateTime.UtcNow.AddMonths(1) : null,
                ServiceRadiusKm = 5 + i % 6,
                BaseLatitude = lat,
                BaseLongitude = lon,
                District = i % 5 == 0 ? "Üsküdar" : "Kadıköy",
                AverageRating = 3.5 + rnd.NextDouble() * 1.5,
                CompletedJobs = rnd.Next(5, 120),
                CommissionRate = i % 7 == 0 ? 0.10 : 0.15,
                TaxNumber = $"10{i:D8}",
                Iban = $"TR{i:D2}000000000000000000000{i % 10}",
                IsAvailable = true
            };
            db.CraftsmanProfiles.Add(profile);
            db.CraftsmanCategories.Add(new CraftsmanCategory
            {
                CraftsmanProfileId = profileId,
                ServiceCategoryId = cat.Id
            });
            if (i % 3 == 0)
            {
                db.CraftsmanCategories.Add(new CraftsmanCategory
                {
                    CraftsmanProfileId = profileId,
                    ServiceCategoryId = cats[(i + 1) % cats.Count].Id
                });
            }
        }

        // Pilot talep iş emirleri
        var sampleOrder = new WorkOrder
        {
            Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
            PublicCode = "IE-PILOT-0001",
            CustomerId = customer.Id,
            CategoryId = cats[0].Id,
            AddressId = address.Id,
            Urgency = JobUrgency.Emergency,
            Status = WorkOrderStatus.Matching,
            Title = "Priz kıvılcım çıkarıyor",
            Description = "Salon prizi yanık kokuyor, acil.",
            QuotedAmount = 750,
            PublishedAtUtc = DateTime.UtcNow,
            MatchingDeadlineUtc = DateTime.UtcNow.AddMinutes(5)
        };
        sampleOrder.Media.Add(new WorkOrderMedia { Url = "/media/pilot-priz.jpg", Kind = "before" });
        sampleOrder.StatusHistory.Add(new WorkOrderStatusHistory
        {
            FromStatus = WorkOrderStatus.Draft,
            ToStatus = WorkOrderStatus.Matching,
            Note = "Pilot seed"
        });
        db.WorkOrders.Add(sampleOrder);

        await db.SaveChangesAsync();
    }
}
