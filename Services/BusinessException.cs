namespace BookUs.Services;

public class BusinessException(string message,string code="validation_failed") : InvalidOperationException(message)
{
    public string Code {get;}=code;
}
public sealed class ConflictException(string message,string code="conflict",IReadOnlyList<CartIssue>? items=null):BusinessException(message,code)
{
    public IReadOnlyList<CartIssue>? Items {get;}=items;
}
public sealed record CartIssue(int BookId,string Title,string[] Reasons,int Quantity,decimal CurrentUnitPrice,int CurrentStock,decimal? ObservedUnitPrice,int? ObservedStock);

public static class Pagination
{
    public static int Offset(int page,int size=20)
    {
        var offset=((long)page-1)*size;
        if(page<1||size is <1 or >100||offset>int.MaxValue)
            throw new BusinessException("Page phải từ 1, pageSize từ 1 đến 100 và offset không vượt Int32.","invalid_pagination");
        return (int)offset;
    }
}
