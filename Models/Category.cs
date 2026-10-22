using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookUs.Models;

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Cây danh mục cha - con (self-referencing)
    public int? ParentCategoryId { get; set; }

    [ForeignKey(nameof(ParentCategoryId))]
    public Category? ParentCategory { get; set; }

    // Navigation
    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();
}
