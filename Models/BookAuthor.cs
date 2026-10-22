using System.ComponentModel.DataAnnotations.Schema;

namespace BookUs.Models;

// Bảng trung gian Many-to-Many: Book <-> Author (Composite PK)
public class BookAuthor
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int AuthorId { get; set; }
    public Author Author { get; set; } = null!;
}
