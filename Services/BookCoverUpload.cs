namespace BookUs.Services;

public static class BookCoverUpload
{
    public const int MaxBytes = 5 * 1024 * 1024;

    public static async Task<(string? Url, string? Error)> SaveAsync(IFormFile file, IWebHostEnvironment env)
    {
        if (file.Length <= 0 || file.Length > MaxBytes) return (null, "Ảnh bìa phải có dung lượng từ 1 byte đến 5 MB.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp")) return (null, "Chỉ hỗ trợ ảnh JPG, PNG hoặc WebP.");
        using var data = new MemoryStream();
        await using var source = file.OpenReadStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            if (data.Length + read > MaxBytes) return (null, "Ảnh bìa vượt quá 5 MB.");
            await data.WriteAsync(buffer.AsMemory(0, read));
        }
        var bytes = data.ToArray();
        var valid = ext switch
        {
            ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255,
            ".png" => bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => bytes.Length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
        if (!valid) return (null, "Nội dung file không khớp định dạng ảnh đã chọn.");
        var name = Guid.NewGuid().ToString("N") + ext;
        var folder = Path.Combine(env.WebRootPath, "uploads", "books");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await output.WriteAsync(bytes);
        }
        catch
        {
            if (File.Exists(path)) File.Delete(path);
            throw;
        }
        return ($"/uploads/books/{name}", null);
    }

    public static void RemoveNewUpload(string? url, IWebHostEnvironment env)
    {
        if (url == null || !url.StartsWith("/uploads/books/", StringComparison.Ordinal)) return;
        var path = Path.Combine(env.WebRootPath, "uploads", "books", Path.GetFileName(url));
        if (File.Exists(path)) File.Delete(path);
    }
}
