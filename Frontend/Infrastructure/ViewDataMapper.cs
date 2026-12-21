using System.Text.Json;
using System.Text.Json.Nodes;
using BookUs.Frontend.Models;
namespace BookUs.Frontend.Infrastructure;
public static class ViewDataMapper
{
    public static T As<T>(this JsonNode? node)=>node!.Deserialize<T>(ApiClient.Json)!;
    public static Book Book(JsonNode node,ApiClient api)
    {
        var copy=node.DeepClone();copy.AsObject().Remove("publisher");var book=copy.As<Book>();book.CoverImageUrl=api.Image(book.CoverImageUrl);
        book.BookAuthors=node["authors"]?.AsArray().Select(a=>new BookAuthor{AuthorId=a!["authorId"]!.GetValue<int>(),Author=new Author{Id=a["authorId"]!.GetValue<int>(),FullName=a["fullName"]!.GetValue<string>()}}).ToList()??[];
        book.BookCategories=node["categories"]?.AsArray().Select(c=>new BookCategory{CategoryId=c!["categoryId"]!.GetValue<int>(),Category=new Category{Id=c["categoryId"]!.GetValue<int>(),Name=c["name"]!.GetValue<string>()}}).ToList()??[];
        if(node["publisher"] is not null)book.Publisher=new Publisher{Id=book.PublisherId??0,Name=node["publisher"]!.GetValue<string>()};return book;
    }
    public static List<Category> Tree(List<Category> categories)
    {
        foreach(var c in categories)c.Children=categories.Where(x=>x.ParentCategoryId==c.Id).ToList();return categories.Where(x=>x.ParentCategoryId is null).ToList();
    }
}
