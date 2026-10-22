using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class Author
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Bio { get; set; }

    // Navigation
    public ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
}
