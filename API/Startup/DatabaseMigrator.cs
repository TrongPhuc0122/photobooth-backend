using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace API.Startup;

// Áp dụng migration lúc khởi động, nhưng chặn migration làm mất dữ liệu nếu chưa được duyệt.
public static class DatabaseMigrator
{
    public static void Migrate(AppDbContext db, ILogger logger, bool allowDestructive)
    {
        var pending = db.Database.GetPendingMigrations().ToList();
        if (pending.Count == 0) return;

        // DB mới tinh (chưa có migration nào): không có dữ liệu để mất, cho chạy hết
        var freshDatabase = !db.Database.GetAppliedMigrations().Any();
        var destructive = freshDatabase ? [] : FindDestructive(db, pending);
        if (destructive.Count > 0 && !allowDestructive)
        {
            foreach (var d in destructive)
                logger.LogError("Migration {Migration} làm mất dữ liệu: {Operation}", d.Migration, d.Operation);
            throw new InvalidOperationException(
                "Có migration xoá bảng/cột/dữ liệu chưa được duyệt. Kiểm tra log, backup DB, " +
                "rồi chạy lại với Database__AllowDestructiveMigrations=true (hoặc áp dụng migration thủ công).");
        }

        logger.LogInformation("Áp dụng {Count} migration: {Names}", pending.Count, string.Join(", ", pending));
        db.Database.Migrate();
        logger.LogInformation("Migration xong");
    }

    private static List<(string Migration, string Operation)> FindDestructive(AppDbContext db, List<string> pending)
    {
        var assembly = db.GetService<IMigrationsAssembly>();
        var provider = db.Database.ProviderName!;
        var result = new List<(string, string)>();

        foreach (var id in pending)
        {
            if (!assembly.Migrations.TryGetValue(id, out var type)) continue;
            var migration = assembly.CreateMigration(type, provider);
            foreach (var op in migration.UpOperations)
            {
                var desc = op switch
                {
                    DropTableOperation t => $"DROP TABLE {t.Name}",
                    DropColumnOperation c => $"DROP COLUMN {c.Table}.{c.Name}",
                    DropSchemaOperation s => $"DROP SCHEMA {s.Name}",
                    DeleteDataOperation d => $"DELETE FROM {d.Table}",
                    _ => null
                };
                if (desc != null) result.Add((id, desc));
            }
        }
        return result;
    }
}
