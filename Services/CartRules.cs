using BookUs.Models;
namespace BookUs.Services;

public static class CartRules
{
    public static CartIssue Issue(CartItem item,params string[] reasons)=>new(item.BookId,item.Book.Title,reasons,item.Quantity,item.Book.SalePrice,item.Book.StockQuantity,item.LastSeenUnitPrice,item.LastSeenStockQuantity);
    public static CartIssue[] Issues(Cart cart)=>cart.Items.Select(item=>
    {
        var reasons=new List<string>();
        if(item.LastSeenUnitPrice is null||item.LastSeenStockQuantity is null)reasons.Add("observation_missing");
        if(item.LastSeenUnitPrice.HasValue&&item.LastSeenUnitPrice!=item.Book.SalePrice)reasons.Add("price_changed");
        if(item.LastSeenStockQuantity.HasValue&&item.LastSeenStockQuantity!=item.Book.StockQuantity)reasons.Add("stock_changed");
        if(item.Book.IsDeleted||!item.Book.IsForSale)reasons.Add("not_for_sale");
        if(item.Quantity>item.Book.StockQuantity)reasons.Add("insufficient_stock");
        return Issue(item,reasons.ToArray());
    }).Where(x=>x.Reasons.Length>0).ToArray();

    public static void RequireReady(Cart cart)
    {
        if(cart.Items.Count==0)throw new BusinessException("Giỏ hàng trống.","cart_empty");
        var issues=Issues(cart);
        if(issues.Length>0)throw new ConflictException("Giá/tồn hoặc tình trạng sách đã thay đổi. Rà soát giỏ và xác nhận lại.","cart_review_required",issues);
    }
    public static CartIssue[] TicketChanges(Cart cart,CheckoutLine[] lines)
    {
        var issues=new List<CartIssue>();
        foreach(var item in cart.Items)
        {
            var old=lines.SingleOrDefault(x=>x.BookId==item.BookId);
            if(old is null||old.Quantity!=item.Quantity||old.Price!=item.Book.SalePrice||old.StockQuantity!=item.Book.StockQuantity)
                issues.Add(Issue(item,"checkout_changed"));
        }
        foreach(var removed in lines.Where(x=>!cart.Items.Any(i=>i.BookId==x.BookId)))
            issues.Add(new(removed.BookId,"",["removed_from_cart"],removed.Quantity,removed.Price,0,null,null));
        return issues.ToArray();
    }
}
