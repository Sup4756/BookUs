namespace BookUs.Models;

// Bảng trung gian Many-to-Many: Book <-> Category (Composite PK)
public class BookCategory
{
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
