using ApiaryManager.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ApiaryManager.Web.Data;

/// <summary>Създава базата данни, ролите, началните акаунти и примерни данни.</summary>
public static class DbSeeder
{
    public const string AdminEmail = "admin@apiary.bg";
    public const string AdminPassword = "Admin123!";
    public const string UserEmail = "user@apiary.bg";
    public const string UserPassword = "User123!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiaryDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.EnsureCreatedAsync();

        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Главен пчелар (админ)", Roles.Admin);
        await EnsureUserAsync(userManager, UserEmail, UserPassword, "Примерен потребител", Roles.User);

        if (!await db.Apiaries.AnyAsync())
            await SeedSampleDataAsync(db);
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
    {
        if (await userManager.FindByEmailAsync(email) != null) return;
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName };
        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
    }

    public static async Task SeedSampleDataAsync(ApiaryDbContext db)
    {
        var apiaries = new List<Apiary>
        {
            new() { Name = "Пчелин „Липите“", Location = "с. Брестовица, обл. Пловдив", Latitude = 42.0897, Longitude = 24.5944, EstablishedOn = new DateTime(2012, 4, 1), AreaSqMeters = 1200, IsOrganic = true, Notes = "Близо до липова гора." },
            new() { Name = "Пчелин „Родопа“", Location = "гр. Смолян", Latitude = 41.5770, Longitude = 24.7120, EstablishedOn = new DateTime(2016, 5, 15), AreaSqMeters = 800, IsOrganic = true },
            new() { Name = "Пчелин „Тракия“", Location = "с. Труд, обл. Пловдив", Latitude = 42.2289, Longitude = 24.7333, EstablishedOn = new DateTime(2018, 3, 20), AreaSqMeters = 2500, IsOrganic = false, Notes = "Слънчогледови и рапични ниви наоколо." },
            new() { Name = "Пчелин „Балкан“", Location = "гр. Карлово", Latitude = 42.6431, Longitude = 24.8070, EstablishedOn = new DateTime(2010, 6, 1), AreaSqMeters = 1500, IsOrganic = true },
            new() { Name = "Пчелин „Странджа“", Location = "с. Бръшлян, обл. Бургас", Latitude = 42.0350, Longitude = 27.4890, EstablishedOn = new DateTime(2020, 4, 10), AreaSqMeters = 600, IsOrganic = true, Notes = "Манов мед от дъбови гори." },
            new() { Name = "Пчелин „Дунав“", Location = "гр. Свищов", Latitude = 43.6167, Longitude = 25.3500, EstablishedOn = new DateTime(2015, 5, 5), AreaSqMeters = 3000, IsOrganic = false },
            new() { Name = "Пчелин „Пирин“", Location = "гр. Банско", Latitude = 41.8383, Longitude = 23.4885, EstablishedOn = new DateTime(2019, 7, 1), AreaSqMeters = 450, IsOrganic = true },
            new() { Name = "Пчелин „Добруджа“", Location = "гр. Добрич", Latitude = 43.5726, Longitude = 27.8273, EstablishedOn = new DateTime(2014, 4, 25), AreaSqMeters = 4000, IsOrganic = false },
        };
        db.Apiaries.AddRange(apiaries);

        var breeds = new[] { "Българска (Apis mellifera rodopica)", "Карника", "Бъкфаст", "Италианка", null };
        var types = Enum.GetValues<HiveType>();
        var hives = new List<Hive>();
        for (var i = 0; i < 36; i++)
        {
            var apiary = apiaries[i % apiaries.Count];
            hives.Add(new Hive
            {
                Code = $"K-{i + 1:000}",
                HiveType = types[i % types.Length],
                QueenBreed = breeds[i % breeds.Length],
                QueenYear = 2021 + i % 5,
                FramesCount = 8 + i % 5 * 2,
                InstalledOn = apiary.EstablishedOn.AddMonths(i % 12),
                IsActive = i % 9 != 8,
                Apiary = apiary
            });
        }
        db.Hives.AddRange(hives);

        var inspectors = new[] { "Иван Пчеларов", "Мария Медова", "Георги Восъков", "Елена Цветкова" };
        var diseases = new[] { null, null, null, "Вароатоза", null, "Нозематоза", null, null };
        var inspections = new List<Inspection>();
        for (var i = 0; i < 60; i++)
        {
            inspections.Add(new Inspection
            {
                Hive = hives[(i * 5) % hives.Count],
                InspectionDate = DateTime.Today.AddDays(-4 * i - 1),
                Inspector = inspectors[i % inspectors.Length],
                ColonyStrength = 3 + i % 8,
                TemperatureC = Math.Round(12 + (i * 7) % 20 + 0.5 * (i % 2), 1),
                QueenSeen = i % 3 != 0,
                DiseaseDetected = diseases[i % diseases.Length],
                Notes = i % 6 == 0 ? "Добавена нова рамка с восъчна основа." : null
            });
        }
        db.Inspections.AddRange(inspections);

        var honeyTypes = Enum.GetValues<HoneyType>();
        var harvests = new List<HoneyHarvest>();
        for (var i = 0; i < 40; i++)
        {
            var type = honeyTypes[i % honeyTypes.Length];
            harvests.Add(new HoneyHarvest
            {
                Hive = hives[(i * 7) % hives.Count],
                HarvestDate = DateTime.Today.AddDays(-9 * i - 10),
                HoneyType = type,
                QuantityKg = Math.Round(3 + (i * 37 % 23) + (i % 3) * 0.4, 1),
                MoisturePercent = Math.Round(16.5 + (i % 7) * 0.4, 1),
                PricePerKg = type == HoneyType.Honeydew ? 20m : type == HoneyType.Acacia ? 16m : 12m,
                IsSold = i % 3 != 0,
                Notes = i % 5 == 0 ? "Центрофугиран, филтриран." : null
            });
        }
        db.HoneyHarvests.AddRange(harvests);

        await db.SaveChangesAsync();
    }
}
