using FotoAL.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FotoAL.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(FotoALDbContext db)
    {
        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(
                new Role { Name = "Customer", Description = "FotoAL Müşterisi" },
                new Role { Name = "PhotographerOwner", Description = "Fotoğrafçı İşletme Sahibi" },
                new Role { Name = "PhotographerStaff", Description = "Fotoğrafçı Stüdyo Çalışanı" },
                new Role { Name = "PlatformAdmin", Description = "FotoAL Platform Yöneticisi" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Cities.AnyAsync())
        {
            var istanbul = new City { Name = "İstanbul", PlateCode = 34 };
            var ankara = new City { Name = "Ankara", PlateCode = 6 };
            var izmir = new City { Name = "İzmir", PlateCode = 35 };
            db.Cities.AddRange(istanbul, ankara, izmir);
            await db.SaveChangesAsync();

            db.Districts.AddRange(
                new District { CityId = istanbul.Id, Name = "Kadıköy" },
                new District { CityId = istanbul.Id, Name = "Beşiktaş" },
                new District { CityId = istanbul.Id, Name = "Şişli" },
                new District { CityId = istanbul.Id, Name = "Üsküdar" },
                new District { CityId = ankara.Id, Name = "Çankaya" },
                new District { CityId = ankara.Id, Name = "Yenimahalle" },
                new District { CityId = izmir.Id, Name = "Karşıyaka" },
                new District { CityId = izmir.Id, Name = "Konak" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SubscriptionPlans.AnyAsync())
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan { Name = "Başlangıç", MonthlyPrice = 499m, StorageQuotaBytes = 50L * 1024 * 1024 * 1024, MaxStaffCount = 2 },
                new SubscriptionPlan { Name = "Profesyonel Stüdyo", MonthlyPrice = 999m, StorageQuotaBytes = 250L * 1024 * 1024 * 1024, MaxStaffCount = 10 }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync())
        {
            var hasher = new PasswordHasher<User>();

            var adminRole = await db.Roles.FirstAsync(r => r.Name == "PlatformAdmin");
            var ownerRole = await db.Roles.FirstAsync(r => r.Name == "PhotographerOwner");
            var customerRole = await db.Roles.FirstAsync(r => r.Name == "Customer");

            var admin = new User
            {
                FirstName = "Sistem",
                LastName = "Yöneticisi",
                Email = "admin@fotoal.com",
                EmailVerified = true,
                PhoneNumber = "+905550000001",
                PhoneVerified = true
            };
            admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
            admin.UserRoles.Add(new UserRole { RoleId = adminRole.Id });

            var photographer = new User
            {
                FirstName = "Ahmet",
                LastName = "Yılmaz",
                Email = "ahmet@yilmazfotograf.com",
                EmailVerified = true,
                PhoneNumber = "+905551112233",
                PhoneVerified = true,
                PhotographerProfile = new PhotographerProfile { Title = "Kurucu Fotoğrafçı" }
            };
            photographer.PasswordHash = hasher.HashPassword(photographer, "Foto123!");
            photographer.UserRoles.Add(new UserRole { RoleId = ownerRole.Id });

            var customer = new User
            {
                FirstName = "Zeynep",
                LastName = "Kaya",
                Email = "zeynep@example.com",
                EmailVerified = true,
                PhoneNumber = "+905559998877",
                PhoneVerified = true,
                CustomerProfile = new CustomerProfile()
            };
            customer.PasswordHash = hasher.HashPassword(customer, "Musteri123!");
            customer.UserRoles.Add(new UserRole { RoleId = customerRole.Id });

            db.Users.AddRange(admin, photographer, customer);
            await db.SaveChangesAsync();

            // Demo Store
            var kadikoy = await db.Districts.FirstAsync(d => d.Name == "Kadıköy");
            var cankaya = await db.Districts.FirstAsync(d => d.Name == "Çankaya");

            var store1 = new Store
            {
                Name = "Yılmaz Fotoğrafçılık (Demo)",
                Slug = "yilmaz-fotograf",
                Description = "Kadıköy'de 25 yıllık tecrübe ile biyometrik, vesikalık, portre ve düğün fotoğrafçılığı.",
                CityId = kadikoy.CityId,
                DistrictId = kadikoy.Id,
                Address = "Caferağa Mah. Moda Cad. No:42, Kadıköy/İstanbul",
                Phone = "+902163334455",
                MapUrl = "https://maps.google.com/?q=Kadikoy+Istanbul",
                IsActive = true,
                IsApproved = true
            };
            store1.Memberships.Add(new StoreMembership { UserId = photographer.Id, StoreRole = StoreRole.Owner });
            store1.Services.Add(new StoreService { Name = "Biyometrik Fotoğraf (4 Adet + Dijital)", Category = "Biyometrik", Description = "ICAO standartlarına uygun biyometrik çekim ve dijital teslimat.", Price = 350m, DurationMinutes = 15 });
            store1.Services.Add(new StoreService { Name = "Vesikalık Fotoğraf (6 Adet + Dijital)", Category = "Vesikalık", Description = "Hızlı vesikalık çekim ve Fotoğraf Kasam'a anında teslimat.", Price = 300m, DurationMinutes = 15 });
            store1.Services.Add(new StoreService { Name = "Stüdyo Portre Çekimi", Category = "Portre", Description = "30 dakikalık profesyonel stüdyo portre çekimi ve 10 düzenlenmiş fotoğraf.", Price = 1750m, DurationMinutes = 30 });

            var printProduct = new StoreProduct
            {
                Name = "Standart Fotoğraf Baskısı",
                Description = "Yüksek kaliteli Fujifilm fotoğraf kağıdına baskı."
            };
            printProduct.Variants.Add(new ProductVariant { Size = "10x15", Finish = "Parlak", HasBorder = false, UnitPrice = 25m });
            printProduct.Variants.Add(new ProductVariant { Size = "13x18", Finish = "Mat", HasBorder = false, UnitPrice = 40m });
            printProduct.Variants.Add(new ProductVariant { Size = "15x21", Finish = "Parlak", HasBorder = true, UnitPrice = 60m });
            store1.Products.Add(printProduct);

            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                store1.WorkingHours.Add(new StoreWorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = new TimeSpan(9, 0, 0),
                    CloseTime = new TimeSpan(19, 0, 0),
                    IsClosed = day == DayOfWeek.Sunday
                });
            }

            var store2 = new Store
            {
                Name = "Anka Stüdyo (Demo)",
                Slug = "anka-studyo",
                Description = "Çankaya'da modern aile, mezuniyet ve kurumsal portre stüdyosu.",
                CityId = cankaya.CityId,
                DistrictId = cankaya.Id,
                Address = "Tunalı Hilmi Cad. No:88, Çankaya/Ankara",
                Phone = "+903124445566",
                IsActive = true,
                IsApproved = true
            };
            store2.Services.Add(new StoreService { Name = "Kurumsal LinkedIn Portresi", Category = "Portre", Price = 1200m, DurationMinutes = 30 });
            store2.Services.Add(new StoreService { Name = "Aile Stüdyo Çekimi", Category = "Aile", Price = 3200m, DurationMinutes = 60 });

            db.Stores.AddRange(store1, store2);
            await db.SaveChangesAsync();
        }
    }
}
