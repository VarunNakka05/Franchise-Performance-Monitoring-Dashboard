using FranchiseMonitoring.Data;
using FranchiseMonitoring.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using FranchiseMonitoring.Models;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o =>
{
    o.ListenLocalhost(5175);
});

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    try
    {
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        bool useMySql = !string.IsNullOrEmpty(connectionString) && !connectionString.Contains("YOUR_MYSQL_PASSWORD");

        if (useMySql)
        {
            try
            {
                var serverVersion = ServerVersion.AutoDetect(connectionString);
                options.UseMySql(connectionString, serverVersion);
                Console.WriteLine("SUCCESS: Connected to MySQL database.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"WARNING: MySQL connection failed ({ex.Message}). Falling back to SQLite.");
                useMySql = false;
            }
        }

        if (!useMySql)
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "App_Data");
            Directory.CreateDirectory(dataDir);
            var sqlitePath = Path.Combine(dataDir, "franchise.db");
            options.UseSqlite($"Data Source={sqlitePath}");
            Console.WriteLine($"Using SQLite database at: {sqlitePath}");
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"CRITICAL ERROR in AddDbContext: {ex.Message}");
    }
});

builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    // app.UseHttpsRedirection();
}

using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            // For SQLite, EnsureCreated is safer if migrations are provider-specific
            db.Database.EnsureCreated();

            // MANUALLY ADD MISSING COLUMNS TO SQLite (if they exist in model but not in DB)
            try
            {
                var columnsToAdd = new[] 
                { 
                    ("Metrics", "ProductName", "TEXT NULL"),
                    ("Metrics", "QuantitySold", "INTEGER DEFAULT 0"),
                    ("Metrics", "UnitPrice", "DECIMAL(18,2) DEFAULT 0"),
                    ("Metrics", "MinStockLevel", "INTEGER DEFAULT 0"),
                    ("Metrics", "SuccessfulOrders", "INTEGER DEFAULT 0"),
                    ("Metrics", "Orders", "INTEGER DEFAULT 0"),
                    ("Metrics", "Quality", "REAL DEFAULT 0"),
                    ("Metrics", "Employees", "INTEGER DEFAULT 0"),
                    ("Metrics", "Rating", "REAL"),
                    ("Franchises", "LastUpdated", "DATETIME"),
                    ("Franchises", "QualityScore", "REAL"),
                    ("Franchises", "IsActive", "INTEGER"),
                    ("Franchises", "CreatedAt", "DATETIME")
                };

                foreach (var (table, col, type) in columnsToAdd)
                {
                    try 
                    { 
                        // Use a safer way to check and add columns
                        db.Database.ExecuteSqlRaw($"ALTER TABLE {table} ADD COLUMN {col} {type}");
                        Console.WriteLine($"Successfully added {col} to {table}");
                    } 
                    catch (Exception ex) 
                    { 
                        // Silently handle if column exists, log others if they seem critical
                        if (!ex.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase) && 
                            !ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                        {
                            // If it's the non-constant default error, try without default
                            if (ex.Message.Contains("non-constant default", StringComparison.OrdinalIgnoreCase))
                            {
                                try
                                {
                                    var typeWithoutDefault = type.Split("DEFAULT")[0].Trim();
                                    db.Database.ExecuteSqlRaw($"ALTER TABLE {table} ADD COLUMN {col} {typeWithoutDefault}");
                                    Console.WriteLine($"Added {col} to {table} (without default)");
                                }
                                catch { /* Ignore */ }
                            }
                        }
                    }
                }

                // Ensure QualityScores table exists in SQLite
                try
                {
                    db.Database.ExecuteSqlRaw(@"
                        CREATE TABLE IF NOT EXISTS QualityScores (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            FranchiseId INTEGER NOT NULL UNIQUE,
                            Score REAL DEFAULT 0,
                            LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP,
                            FOREIGN KEY (FranchiseId) REFERENCES Franchises(Id) ON DELETE CASCADE
                        );
                    ");
                    Console.WriteLine("QualityScores table verified.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"QualityScores Table Creation Warning: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SQLite Schema Sync Warning: {ex.Message}");
            }
        }
        else
        {
            try { db.Database.Migrate(); } catch { db.Database.EnsureCreated(); }
        }

        // Add some dummy data for demonstration if empty
        if (!db.Users.Any())
        {
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var admin = new User
            {
                Username = "admin",
                Email = "admin@example.com",
                Contact = "N/A",
                Role = "Admin",
                CreatedAt = DateTime.Now,
                Password = auth.HashPassword("admin123")
            };
            db.Users.Add(admin);
            
            var bOwner = new User
            {
                Username = "business",
                Email = "business@example.com",
                Contact = "1234567890",
                Role = "Business Owner",
                CreatedAt = DateTime.Now,
                Password = auth.HashPassword("business123")
            };
            db.Users.Add(bOwner);
            
            var fOwner = new User
            {
                Username = "franchise",
                Email = "franchise@example.com",
                Contact = "0987654321",
                Role = "Franchise Owner",
                CreatedAt = DateTime.Now,
                Password = auth.HashPassword("franchise123")
            };
            db.Users.Add(fOwner);
            db.SaveChanges();

            // Seed a business for the business owner
            var business = new Business
            {
                Name = "Global Foods Corp",
                Type = "International Food Chain",
                OwnerId = bOwner.Id,
                CreatedAt = DateTime.Now
            };
            db.Businesses.Add(business);
            db.SaveChanges();

            // Seed a franchise for the franchise owner
            var franchise = new Franchise
            {
                Name = "Downtown Pizza",
                Location = "123 Main St",
                BusinessId = business.Id,
                OwnerId = fOwner.Id,
                CreatedAt = DateTime.Now
            };
            db.Franchises.Add(franchise);
            db.SaveChanges();

            // Seed metrics
            db.Metrics.AddRange(
                new Metric { FranchiseId = franchise.Id, ProductName = "Pizza Large", QuantitySold = 10, UnitPrice = 500, Sales = 5000, Revenue = 4500, Stock = 50, MinStockLevel = 20, DateRecorded = DateTime.Today, Orders = 12, SuccessfulOrders = 10, Rating = 4.5 },
                new Metric { FranchiseId = franchise.Id, ProductName = "Burger Combo", QuantitySold = 15, UnitPrice = 200, Sales = 3000, Revenue = 2700, Stock = 15, MinStockLevel = 20, DateRecorded = DateTime.Today, Orders = 18, SuccessfulOrders = 15, Rating = 4.2 },
                new Metric { FranchiseId = franchise.Id, ProductName = "Coke 500ml", QuantitySold = 20, UnitPrice = 50, Sales = 1000, Revenue = 900, Stock = 5, MinStockLevel = 10, DateRecorded = DateTime.Today, Orders = 20, SuccessfulOrders = 20, Rating = 4.8 }
            );
            db.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"ERROR in Migration/Seeding: {ex.Message}");
    }
}

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

// app.UseAuthorization(); // Removed as we use custom session auth instead of ASP.NET Identity

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

// Log listening addresses after start
app.Lifetime.ApplicationStarted.Register(() =>
{
    try
    {
        Console.WriteLine("Application started successfully.");
        Console.WriteLine("Navigate to: http://localhost:5175");
    }
    catch
    {
        // ignore
    }
});

try
{
    Console.WriteLine("Starting the application...");
    app.Run();
}
catch (Exception ex)
{
    Console.Error.WriteLine("Hosting failed to start");
    Console.Error.WriteLine(ex.ToString());
    throw;
}
