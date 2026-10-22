using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class Publisher
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    // Navigation
    public ICollection<Book> Books { get; set; } = new List<Book>();
}
