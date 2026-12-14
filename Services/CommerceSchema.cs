using BookUs.Data;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public static class CommerceSchema
{
    public static async Task EnsureAsync(ApplicationDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        string[] statements =
        [
            """CREATE TABLE IF NOT EXISTS "BookEditions" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "BookId" INTEGER NOT NULL, "Name" TEXT NOT NULL, "Format" TEXT NULL, "Price" TEXT NOT NULL, "StockQuantity" INTEGER NOT NULL, "ImageUrl" TEXT NULL)""",
            """CREATE TABLE IF NOT EXISTS "BookCollections" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Name" TEXT NOT NULL, "Description" TEXT NULL)""",
            """CREATE TABLE IF NOT EXISTS "BookCollectionItems" ("BookId" INTEGER NOT NULL, "CollectionId" INTEGER NOT NULL, PRIMARY KEY ("BookId","CollectionId"))""",
            """CREATE TABLE IF NOT EXISTS "BookFormatGuides" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "CategoryId" INTEGER NOT NULL, "FormatName" TEXT NOT NULL, "Dimensions" TEXT NOT NULL, "Note" TEXT NULL)""",
            """CREATE TABLE IF NOT EXISTS "CustomerAddresses" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "UserId" TEXT NOT NULL, "Recipient" TEXT NOT NULL, "Phone" TEXT NOT NULL, "Line" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "SaleOrders" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "UserId" TEXT NOT NULL, "Status" TEXT NOT NULL, "Total" TEXT NOT NULL, "ShippingAddress" TEXT NOT NULL, "TrackingCode" TEXT NULL, "CreatedAt" TEXT NOT NULL, "CompletedAt" TEXT NULL, "PointsGranted" INTEGER NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "SaleOrderItems" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrderId" INTEGER NOT NULL, "BookId" INTEGER NOT NULL, "EditionId" INTEGER NULL, "Quantity" INTEGER NOT NULL, "UnitPrice" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "PaymentTransactions" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrderId" INTEGER NOT NULL, "Type" TEXT NOT NULL, "Status" TEXT NOT NULL, "Amount" TEXT NOT NULL, "Reference" TEXT NULL, "CreatedAt" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "ReturnRequests" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrderItemId" INTEGER NOT NULL, "Quantity" INTEGER NOT NULL, "Status" TEXT NOT NULL, "Reason" TEXT NOT NULL, "CreatedAt" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "BookStores" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "Name" TEXT NOT NULL, "Address" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "StoreStocks" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "StoreId" INTEGER NOT NULL, "BookId" INTEGER NOT NULL, "Quantity" INTEGER NOT NULL)""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_StoreStocks_StoreId_BookId" ON "StoreStocks" ("StoreId","BookId")""",
            """CREATE TABLE IF NOT EXISTS "StockMovements" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "StoreId" INTEGER NOT NULL, "BookId" INTEGER NOT NULL, "Change" INTEGER NOT NULL, "Reason" TEXT NOT NULL, "CreatedAt" TEXT NOT NULL)""",
            """CREATE TABLE IF NOT EXISTS "PointEntries" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "UserId" TEXT NOT NULL, "OrderId" INTEGER NOT NULL, "Change" INTEGER NOT NULL, "Reason" TEXT NOT NULL, "CreatedAt" TEXT NOT NULL)"""
        ];
        foreach (var statement in statements) await db.Database.ExecuteSqlRawAsync(statement);
    }
}
