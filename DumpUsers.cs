using System;
using Microsoft.EntityFrameworkCore;
using FranchiseMonitoring.Data;
using FranchiseMonitoring.Models;
using System.Linq;
using System.IO;

var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
var dataDir = Path.Combine(AppContext.BaseDirectory, "App_Data");
var sqlitePath = Path.Combine(dataDir, "franchise.db");
optionsBuilder.UseSqlite($"Data Source={sqlitePath}");

using var db = new AppDbContext(optionsBuilder.Options);
try {
    var users = db.Users.ToList();
    Console.WriteLine($"Found {users.Count} users:");
    foreach (var u in users) {
        Console.WriteLine($"- {u.Username} ({u.Role})");
    }
} catch (Exception ex) {
    Console.WriteLine($"ERROR: {ex.Message}");
}
