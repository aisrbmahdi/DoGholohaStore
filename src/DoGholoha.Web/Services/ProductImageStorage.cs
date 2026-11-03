namespace DoGholoha.Web.Services;

public class ProductImageStorage(IWebHostEnvironment env, ILogger<ProductImageStorage> logger)
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"
    };

    public async Task<string?> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        if (file.Length <= 0 || file.Length > 5 * 1024 * 1024)
            throw new InvalidOperationException("حجم تصویر باید کمتر از ۵ مگابایت باشد.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !Allowed.Contains(ext))
            throw new InvalidOperationException("فرمت مجاز: jpg, png, webp, gif, svg");

        var dir = Path.Combine(env.WebRootPath, "images", "uploads");
        Directory.CreateDirectory(dir);
        var name = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var path = Path.Combine(dir, name);
        await using var stream = File.Create(path);
        await file.CopyToAsync(stream, ct);
        logger.LogInformation("Uploaded product image {Name}", name);
        return $"/images/uploads/{name}";
    }

    public bool TryDelete(string? relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl)) return false;
        if (!relativeUrl.StartsWith("/images/uploads/", StringComparison.OrdinalIgnoreCase))
            return false;
        var full = Path.Combine(env.WebRootPath, relativeUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) return false;
        File.Delete(full);
        return true;
    }
}
