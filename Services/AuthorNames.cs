using BookUs.Data;
using BookUs.Models;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public static class AuthorNames
{
    public static string Normalize(string value) => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string[] Parse(string? value) => (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(Normalize).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static async Task<int[]> ResolveAsync(ApplicationDbContext db, string? value)
    {
        var names = Parse(value);
        var authors = await db.Authors.ToListAsync();
        var ids = new List<int>();
        foreach (var name in names)
        {
            var author = authors.FirstOrDefault(x => Normalize(x.FullName).Equals(name, StringComparison.OrdinalIgnoreCase));
            if (author is null)
            {
                author = new Author { FullName = name };
                db.Authors.Add(author);
                authors.Add(author);
                await db.SaveChangesAsync();
            }
            ids.Add(author.Id);
        }
        return ids.ToArray();
    }
}
