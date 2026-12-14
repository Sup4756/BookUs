using BookUs.Data;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace BookUs.Services;

public static class ReadingSchema
{
    private static async Task<int> SqliteTableCountAsync(ApplicationDbContext db) =>
        (await db.Database.SqlQueryRaw<string>("""
            SELECT name AS Value FROM sqlite_master
            WHERE type = 'table' AND name IN ('BookshelfEntries', 'BookReviews', 'BookQuotes')
            """).ToListAsync()).Count;

    public static async Task<bool> ReadyAsync(ApplicationDbContext db)
    {
        if (db.Database.IsSqlite()) return await SqliteTableCountAsync(db) == 3;
        try { await db.BookReviews.AnyAsync(); await db.BookQuotes.AnyAsync(); await db.BookshelfEntries.AnyAsync(); return true; }
        catch (DbException) { return false; }
    }

    // The existing SQLite catalog was created with EnsureCreated. Add the three
    // reading tables without recreating the catalog or the account table.
    public static async Task EnsureAsync(ApplicationDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var existing = await SqliteTableCountAsync(db);
        if (existing == 3) return;
        if (existing != 0)
            throw new InvalidOperationException("Database chỉ có một phần bảng đọc sách; cần kiểm tra schema trước khi tiếp tục.");

        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "BookshelfEntries" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "UserId" TEXT NOT NULL,
                "BookId" INTEGER NOT NULL,
                "Status" INTEGER NOT NULL CHECK ("Status" >= 0 AND "Status" <= 2),
                "UpdatedAt" TEXT NOT NULL,
                FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
                FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "BookReviews" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "UserId" TEXT NOT NULL,
                "BookId" INTEGER NOT NULL,
                "Body" TEXT NOT NULL,
                "Status" INTEGER NOT NULL CHECK ("Status" >= 0 AND "Status" <= 3),
                "IsDeleted" INTEGER NOT NULL,
                "RejectionReason" TEXT NULL,
                "ModeratorId" TEXT NULL,
                "ModeratedAt" TEXT NULL,
                "UpdatedAt" TEXT NOT NULL,
                "Revision" TEXT NOT NULL,
                "Rating" INTEGER NOT NULL CHECK ("Rating" >= 1 AND "Rating" <= 5),
                FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
                FOREIGN KEY ("ModeratorId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
                FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "BookQuotes" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "UserId" TEXT NOT NULL,
                "BookId" INTEGER NOT NULL,
                "Body" TEXT NOT NULL,
                "Status" INTEGER NOT NULL CHECK ("Status" >= 0 AND "Status" <= 3),
                "IsDeleted" INTEGER NOT NULL,
                "RejectionReason" TEXT NULL,
                "ModeratorId" TEXT NULL,
                "ModeratedAt" TEXT NULL,
                "UpdatedAt" TEXT NOT NULL,
                "Revision" TEXT NOT NULL,
                "PageNumber" INTEGER NULL CHECK ("PageNumber" IS NULL OR ("PageNumber" >= 1 AND "PageNumber" <= 100000)),
                "SubmissionKey" TEXT NOT NULL,
                FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
                FOREIGN KEY ("ModeratorId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
                FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
            );
            """);
        foreach (var index in new[]
        {
            "CREATE UNIQUE INDEX \"IX_BookshelfEntries_UserId_BookId\" ON \"BookshelfEntries\" (\"UserId\", \"BookId\")",
            "CREATE INDEX \"IX_BookshelfEntries_BookId\" ON \"BookshelfEntries\" (\"BookId\")",
            "CREATE UNIQUE INDEX \"IX_BookReviews_UserId_BookId\" ON \"BookReviews\" (\"UserId\", \"BookId\")",
            "CREATE INDEX \"IX_BookReviews_BookId_Status_IsDeleted\" ON \"BookReviews\" (\"BookId\", \"Status\", \"IsDeleted\")",
            "CREATE INDEX \"IX_BookReviews_ModeratorId\" ON \"BookReviews\" (\"ModeratorId\")",
            "CREATE UNIQUE INDEX \"IX_BookQuotes_UserId_SubmissionKey\" ON \"BookQuotes\" (\"UserId\", \"SubmissionKey\")",
            "CREATE INDEX \"IX_BookQuotes_BookId_Status_IsDeleted\" ON \"BookQuotes\" (\"BookId\", \"Status\", \"IsDeleted\")",
            "CREATE INDEX \"IX_BookQuotes_ModeratorId\" ON \"BookQuotes\" (\"ModeratorId\")"
        })
            await db.Database.ExecuteSqlRawAsync(index);

        // The old catalog ratings were sample values without corresponding reviews.
        await db.Database.ExecuteSqlRawAsync("UPDATE \"Books\" SET \"AverageRating\" = 0, \"ReviewCount\" = 0;");
        await tx.CommitAsync();
    }
}
