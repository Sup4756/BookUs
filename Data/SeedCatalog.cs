namespace BookUs.Data;

// SeedId preserves the old seed label; SKU remains the key across database rebuilds.
public sealed record SeedBook(int SeedId, string Sku, string Title, string Author, string Publisher,
    int PublishYear, int Pages, string CoverFile, decimal OriginalPrice, decimal SalePrice,
    int Stock, string LegacyIsbn, string? Isbn);

public static class SeedCatalog
{
    public static readonly IReadOnlyDictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        ["VH-0001"] = "Một cuốn sách dành cho người lớn từng là trẻ con. Câu chuyện nhẹ nhàng đưa người đọc trở về những năm tháng hồn nhiên nhất.",
        ["VH-0002"] = "Hành trình của chàng chăn cừu Santiago đi tìm kho báu và khám phá vận mệnh của chính mình.",
        ["KN-0001"] = "Cuốn sách kinh điển về nghệ thuật giao tiếp, thu phục lòng người và tạo ảnh hưởng tích cực.",
        ["KT-0001"] = "19 câu chuyện ngắn khám phá cách con người suy nghĩ về tiền bạc và đưa ra quyết định tài chính.",
        ["VH-0003"] = "Tiểu thuyết về tuổi trẻ, tình yêu và mất mát tại Tokyo cuối thập niên 1960.",
        ["CN-0001"] = "Cẩm nang về cách viết mã sạch, dễ đọc và dễ bảo trì dành cho lập trình viên.",
        ["TN-0001"] = "Chuyến phiêu lưu của chú Dế Mèn qua thế giới loài vật đầy màu sắc.",
        ["VH-0004"] = "Câu chuyện tình đơn phương của Ngạn dành cho Hà Lan suốt nhiều năm.",
        ["KT-0002"] = "Ấn bản cũ đã ngừng kinh doanh.",
    };

    public static readonly SeedBook[] Books =
    [
        new(1, "VH-0001", "Cho tôi xin một vé đi tuổi thơ", "Nguyễn Nhật Ánh", "NXB Trẻ", 2023, 220, "ve-di-tuoi-tho.jpg", 95000, 76000, 42, "9786041234561", null),
        new(2, "VH-0002", "Nhà giả kim", "Paulo Coelho", "NXB Hội Nhà Văn", 2022, 228, "nha-gia-kim.jpg", 89000, 69000, 0, "9786041234562", null),
        new(3, "KN-0001", "Đắc nhân tâm", "Dale Carnegie", "NXB Tổng hợp TP.HCM", 2021, 320, "dac-nhan-tam.jpg", 110000, 88000, 120, "9786041234563", null),
        new(4, "KT-0001", "Tâm lý học về tiền", "Morgan Housel", "NXB Lao Động", 2023, 300, "tam-ly-hoc-ve-tien.jpg", 189000, 151000, 8, "9786041234564", null),
        new(5, "VH-0003", "Rừng Na Uy", "Haruki Murakami", "NXB Hội Nhà Văn", 2020, 556, "rung-na-uy.jpg", 145000, 145000, 25, "9786041234565", null),
        new(6, "CN-0001", "Clean Code", "Robert C. Martin", "NXB Lao Động", 2022, 464, "clean-code.jpg", 320000, 272000, 15, "9786041234566", null),
        new(7, "TN-0001", "Dế Mèn phiêu lưu ký", "Tô Hoài", "NXB Kim Đồng", 2021, 144, "de-men-phieu-luu-ky.jpg", 60000, 48000, 60, "9786041234567", "9786041234567"),
        new(8, "VH-0004", "Mắt biếc", "Nguyễn Nhật Ánh", "NXB Trẻ", 2019, 300, "mat-biec.jpg", 110000, 93000, 3, "9786041234568", null),
        new(9, "KT-0002", "Quản trị bằng mục tiêu (bản cũ)", "Morgan Housel", "NXB Lao Động", 2015, 260, "default.jpg", 130000, 99000, 0, "9786041234569", null),
    ];
}

