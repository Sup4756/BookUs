using Microsoft.AspNetCore.Http;

namespace BookUs.Services;

public sealed class BookCoverUpload(IWebHostEnvironment environment)
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<string> SaveAsync(IFormFile file)
    {
        if (file.Length is <= 0 or > MaxBytes)
            throw new InvalidOperationException("Ảnh bìa phải có dung lượng từ 1 byte đến 5 MB.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new InvalidOperationException("Chỉ nhận ảnh JPG, PNG hoặc WebP.");
        await using var input = file.OpenReadStream();
        var header = new byte[12];
        try { await input.ReadExactlyAsync(header); }
        catch (EndOfStreamException) { throw new InvalidOperationException("File ảnh không hợp lệ."); }
        if (!Matches(header, extension))
            throw new InvalidOperationException("Nội dung file không đúng định dạng ảnh đã chọn.");
        var folder = Path.Combine(environment.WebRootPath, "images", "books");
        Directory.CreateDirectory(folder);
        var name = $"upload-{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(folder, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew);
            await output.WriteAsync(header);
            await input.CopyToAsync(output);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        return $"/images/books/{name}";
    }

    public void DeleteNew(string? url)
    {
        if (url is null) return;
        var name = Path.GetFileName(url);
        if (name.StartsWith("upload-", StringComparison.Ordinal) &&
            string.Equals(url, $"/images/books/{name}", StringComparison.Ordinal))
            File.Delete(Path.Combine(environment.WebRootPath, "images", "books", name));
    }

    private static bool Matches(byte[] h, string ext) => ext switch
    {
        ".jpg" or ".jpeg" => h[0] == 0xff && h[1] == 0xd8 && h[2] == 0xff,
        ".png" => h.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        ".webp" => h.AsSpan(0, 4).SequenceEqual("RIFF"u8) && h.AsSpan(8, 4).SequenceEqual("WEBP"u8),
        _ => false
    };
}
