using BookUs.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace BookUs.Data.Migrations;

// Additive migration for the existing EnsureCreated Module 2 database.
// Does not create/drop any Module 2 table. Apply explicitly after backup.


public partial class MtriReadingContent : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        var sql = ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
        m.CreateTable("BookshelfEntries", columns: t => new {
            Id = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true).Annotation("SqlServer:Identity", "1, 1"),
            UserId = t.Column<string>(type: sql ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: false),
            BookId = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false), Status = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
            UpdatedAt = t.Column<DateTime>(type: sql ? "datetime2" : "TEXT", nullable: false)
        }, constraints: t => {
            t.PrimaryKey("PK_BookshelfEntries", x => x.Id);
            t.ForeignKey("FK_BookshelfEntries_Books_BookId", x => x.BookId, "Books", "Id", onDelete: ReferentialAction.Cascade);
            t.ForeignKey("FK_BookshelfEntries_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            t.CheckConstraint("CK_BookshelfEntries_Status", "Status >= 0 AND Status <= 2");
        });
        m.CreateTable("BookReviews", columns: t => new {
            Id = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true).Annotation("SqlServer:Identity", "1, 1"),
            UserId = t.Column<string>(type: sql ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: false), BookId = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
            Body = t.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", maxLength: 5000, nullable: false), Status = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
            IsDeleted = t.Column<bool>(type: sql ? "bit" : "INTEGER", nullable: false), RejectionReason = t.Column<string>(type: sql ? "nvarchar(1000)" : "TEXT", maxLength: 1000, nullable: true),
            ModeratorId = t.Column<string>(type: sql ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: true), ModeratedAt = t.Column<DateTime>(type: sql ? "datetime2" : "TEXT", nullable: true),
            UpdatedAt = t.Column<DateTime>(type: sql ? "datetime2" : "TEXT", nullable: false), Revision = t.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false), Rating = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false)
        }, constraints: t => {
            t.PrimaryKey("PK_BookReviews", x => x.Id);
            t.ForeignKey("FK_BookReviews_Books_BookId", x => x.BookId, "Books", "Id", onDelete: ReferentialAction.Cascade);
            t.ForeignKey("FK_BookReviews_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            t.ForeignKey("FK_BookReviews_Users_ModeratorId", x => x.ModeratorId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            t.CheckConstraint("CK_BookReviews_Rating", "Rating >= 1 AND Rating <= 5");
            t.CheckConstraint("CK_BookReviews_Status", "Status >= 0 AND Status <= 3");
        });
        m.CreateTable("BookQuotes", columns: t => new {
            Id = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true).Annotation("SqlServer:Identity", "1, 1"),
            UserId = t.Column<string>(type: sql ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: false), BookId = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
            Body = t.Column<string>(type: sql ? "nvarchar(max)" : "TEXT", maxLength: 5000, nullable: false), Status = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: false),
            IsDeleted = t.Column<bool>(type: sql ? "bit" : "INTEGER", nullable: false), RejectionReason = t.Column<string>(type: sql ? "nvarchar(1000)" : "TEXT", maxLength: 1000, nullable: true),
            ModeratorId = t.Column<string>(type: sql ? "nvarchar(450)" : "TEXT", maxLength: 450, nullable: true), ModeratedAt = t.Column<DateTime>(type: sql ? "datetime2" : "TEXT", nullable: true),
            UpdatedAt = t.Column<DateTime>(type: sql ? "datetime2" : "TEXT", nullable: false), Revision = t.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false),
            PageNumber = t.Column<int>(type: sql ? "int" : "INTEGER", nullable: true), SubmissionKey = t.Column<Guid>(type: sql ? "uniqueidentifier" : "TEXT", nullable: false)
        }, constraints: t => {
            t.PrimaryKey("PK_BookQuotes", x => x.Id);
            t.ForeignKey("FK_BookQuotes_Books_BookId", x => x.BookId, "Books", "Id", onDelete: ReferentialAction.Cascade);
            t.ForeignKey("FK_BookQuotes_Users_UserId", x => x.UserId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            t.ForeignKey("FK_BookQuotes_Users_ModeratorId", x => x.ModeratorId, "Users", "Id", onDelete: ReferentialAction.Restrict);
            t.CheckConstraint("CK_BookQuotes_Status", "Status >= 0 AND Status <= 3");
            t.CheckConstraint("CK_BookQuotes_PageNumber", "PageNumber IS NULL OR (PageNumber >= 1 AND PageNumber <= 100000)");
        });
        m.CreateIndex("IX_BookshelfEntries_UserId_BookId", "BookshelfEntries", new[] { "UserId", "BookId" }, unique: true);
        m.CreateIndex("IX_BookshelfEntries_BookId", "BookshelfEntries", "BookId");
        m.CreateIndex("IX_BookReviews_UserId_BookId", "BookReviews", new[] { "UserId", "BookId" }, unique: true);
        m.CreateIndex("IX_BookReviews_BookId_Status_IsDeleted", "BookReviews", new[] { "BookId", "Status", "IsDeleted" });
        m.CreateIndex("IX_BookReviews_ModeratorId", "BookReviews", "ModeratorId");
        m.CreateIndex("IX_BookQuotes_BookId_Status_IsDeleted", "BookQuotes", new[] { "BookId", "Status", "IsDeleted" });
        m.CreateIndex("IX_BookQuotes_ModeratorId", "BookQuotes", "ModeratorId");
        m.CreateIndex("IX_BookQuotes_UserId_SubmissionKey", "BookQuotes", new[] { "UserId", "SubmissionKey" }, unique: true);
        // Legacy catalog seeds contained example ratings without real reviews.
        m.Sql("UPDATE Books SET AverageRating = 0, ReviewCount = 0;");
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("BookQuotes"); m.DropTable("BookReviews"); m.DropTable("BookshelfEntries");
        m.Sql("UPDATE Books SET AverageRating = 0, ReviewCount = 0;");
    }
}



