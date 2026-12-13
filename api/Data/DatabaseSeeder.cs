using LeaseManager.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Data;

public static class DatabaseSeeder
{
    public static void Seed(
        LeaseManagerDbContext context,
        IConfiguration configuration)
    {
        // Nie dodajemy ponownie danych do zainicjalizowanej bazy
        if (context.Users.Any() ||
            context.Clients.Any() ||
            context.LeaseContracts.Any())
        {
            return;
        }

        // ==========================================
        // USERS
        // ==========================================

        var adminUsername =
            GetRequiredValue(configuration, "ADMIN_USERNAME");

        var adminPassword =
            GetRequiredValue(configuration, "ADMIN_PASSWORD");

        var userUsername =
            GetRequiredValue(configuration, "USER_USERNAME");

        var userPassword =
            GetRequiredValue(configuration, "USER_PASSWORD");

        var passwordHasher = new PasswordHasher<User>();

        var admin = new User
        {
            Username = adminUsername,
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash = passwordHasher.HashPassword(
            admin,
            adminPassword
        );

        var user = new User
        {
            Username = userUsername,
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            userPassword
        );

        context.Users.AddRange(admin, user);

        // ==========================================
        // CLIENTS
        // ==========================================

        var clientData = new[]
        {
            ("TransLog Sp. z o.o.", "Warszawa"),
            ("BudExpert Sp. z o.o.", "Kraków"),
            ("CargoFlow Sp. z o.o.", "Poznań"),
            ("MetalForm Sp. z o.o.", "Wrocław"),
            ("TechNova Sp. z o.o.", "Gdańsk"),
            ("AgroLand Sp. z o.o.", "Lublin"),
            ("Medica Plus Sp. z o.o.", "Łódź"),
            ("FastCargo Sp. z o.o.", "Katowice"),
            ("AutoPartner Sp. z o.o.", "Warszawa"),
            ("GreenEnergy Sp. z o.o.", "Szczecin"),
            ("Logistics Pro Sp. z o.o.", "Gdynia"),
            ("Construct Plus Sp. z o.o.", "Radom"),
            ("SmartOffice Sp. z o.o.", "Warszawa"),
            ("Industrial Solutions Sp. z o.o.", "Opole"),
            ("NordTransport Sp. z o.o.", "Olsztyn"),
            ("FutureTech Sp. z o.o.", "Rzeszów"),
            ("PolBuild Sp. z o.o.", "Białystok"),
            ("Express Delivery Sp. z o.o.", "Toruń"),
            ("Modern Manufacturing Sp. z o.o.", "Bydgoszcz"),
            ("Premium Logistics Sp. z o.o.", "Warszawa")
        };

        var clients = new List<Client>();

        for (int i = 0; i < clientData.Length; i++)
        {
            var client = new Client
            {
                Name = clientData[i].Item1,
                City = clientData[i].Item2,
                NIP = GenerateTestNip(i + 1),
                Email = $"client{i + 1:D2}@example.com",
                Phone = $"500000{i + 1:D3}",
                CreatedAt = DateTime.UtcNow.AddDays(-365 + i)
            };

            clients.Add(client);
        }

        context.Clients.AddRange(clients);

        // ==========================================
        // ASSETS
        // ==========================================

        var assets = new (string Name, decimal Value)[]
        {
            ("DAF XG 480 FT", 400000m),
            ("Volvo FH 500", 450000m),
            ("Scania R 450", 420000m),
            ("Mercedes-Benz Actros", 440000m),
            ("MAN TGX 18.510", 410000m),
            ("Naczepa Krone", 150000m),
            ("Naczepa Schmitz Cargobull", 165000m),
            ("Toyota Corolla", 105000m),
            ("Toyota RAV4", 165000m),
            ("BMW 320d", 210000m),
            ("Audi A6", 250000m),
            ("Skoda Superb", 155000m),
            ("Ford Transit", 175000m),
            ("Mercedes-Benz Sprinter", 220000m),
            ("Koparka Caterpillar 320", 850000m),
            ("Ładowarka JCB", 480000m),
            ("Wózek widłowy Toyota", 125000m),
            ("Maszyna CNC", 650000m),
            ("Linia produkcyjna", 1200000m),
            ("Ciągnik rolniczy John Deere", 550000m)
        };

        // ==========================================
        // LEASE CONTRACTS
        // ==========================================

        var random = new Random(2026);

        var initialPayments = new decimal[]
        {
            5m, 10m, 15m, 20m, 25m, 30m
        };

        var residualValues = new decimal[]
        {
            1m, 5m, 10m, 15m, 20m, 25m
        };

        var durations = new[]
        {
            24, 36, 48, 60, 72
        };

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var contracts = new List<LeaseContract>();

        for (int i = 1; i <= 60; i++)
        {
            var client = clients[(i - 1) % clients.Count];

            var asset = assets[random.Next(assets.Length)];

            var duration = durations[
                random.Next(durations.Length)
            ];

            var status = i switch
            {
                <= 6 => ContractStatus.Draft,
                <= 12 => ContractStatus.Signed,
                <= 54 => ContractStatus.Active,
                _ => ContractStatus.Completed
            };

            var startDate = status switch
            {
                ContractStatus.Draft =>
                    today.AddMonths(random.Next(2, 5)),

                ContractStatus.Signed =>
                    today.AddDays(random.Next(1, 30)),

                ContractStatus.Active =>
                    today.AddMonths(
                        -random.Next(1, duration)
                    ),

                ContractStatus.Completed =>
                    today.AddMonths(
                        -(duration + random.Next(1, 13))
                    ),

                _ => today
            };

            var endDate = startDate.AddMonths(duration);

            var contract = new LeaseContract
            {
                Name = $"L/{startDate.Year}/{i:D5}",

                Client = client,

                AssetName = asset.Name,

                NetValue = asset.Value,

                InitialPaymentPercent = initialPayments[
                    random.Next(initialPayments.Length)
                ],

                ResidualValuePercent = residualValues[
                    random.Next(residualValues.Length)
                ],

                StartDate = startDate,

                EndDate = endDate,

                Status = status,

                Description =
                    $"Finansowanie przedmiotu: {asset.Name}. " +
                    $"Okres finansowania: {duration} miesięcy.",

                CreatedAt = DateTime.UtcNow.AddDays(
                    -random.Next(1, 180)
                ),

                CreatedBy = i % 3 == 0 ? admin : user
            };

            contracts.Add(contract);
        }

        context.LeaseContracts.AddRange(contracts);

        // Zapis wszystkich danych w jednej transakcji SaveChanges
        context.SaveChanges();
    }

    private static string GetRequiredValue(
        IConfiguration configuration,
        string key)
    {
        var value = configuration[key];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Missing configuration value: {key}"
            );
        }

        return value;
    }

    private static string GenerateTestNip(int number)
    {
        int[] weights = { 6, 5, 7, 2, 3, 4, 5, 6, 7 };

        var candidate = 900000000 + number * 10;

        while (true)
        {
            var digits = candidate.ToString("D9");

            int sum = 0;

            for (int i = 0; i < weights.Length; i++)
            {
                sum += (digits[i] - '0') * weights[i];
            }

            var checksum = sum % 11;

            if (checksum != 10)
            {
                return digits + checksum;
            }

            candidate++;
        }
    }
}