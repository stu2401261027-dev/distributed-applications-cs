namespace ApiaryManager.Web.Infrastructure;

public interface IPhotoService
{
    /// <summary>Проверява файла; връща текст на грешка или null, ако е валиден.</summary>
    string? Validate(IFormFile? file);

    /// <summary>Записва снимката и връща относителния ѝ път (напр. /uploads/hives/xxx.jpg).</summary>
    Task<string> SaveAsync(IFormFile file);

    void Delete(string? relativePath);
}

/// <summary>Качване на корици на книги във wwwroot/uploads/hives.</summary>
public class PhotoService : IPhotoService
{
    public const long MaxBytes = 2 * 1024 * 1024;
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const string Folder = "uploads/hives";

    private readonly IWebHostEnvironment _env;

    public PhotoService(IWebHostEnvironment env) => _env = env;

    public string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;
        if (file.Length > MaxBytes) return "Снимката трябва да е до 2 MB.";
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return "Позволени формати: JPG, PNG, WEBP, GIF.";
        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) return "Файлът не е изображение.";
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var dir = Path.Combine(_env.WebRootPath, Folder);
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using (var stream = File.Create(Path.Combine(dir, name)))
            await file.CopyToAsync(stream);
        return $"/{Folder}/{name}";
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrEmpty(relativePath) || !relativePath.StartsWith($"/{Folder}/")) return;
        var full = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath.TrimStart('/')));
        var root = Path.GetFullPath(Path.Combine(_env.WebRootPath, Folder));
        if (full.StartsWith(root) && File.Exists(full)) File.Delete(full);
    }
}
