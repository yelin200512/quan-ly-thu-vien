namespace MyDotnetProject.Services;

public interface IImageStorage
{
    /// <summary>Trả về thông báo lỗi nếu file không hợp lệ, null nếu hợp lệ hoặc không có file.</summary>
    string? Validate(IFormFile? file);

    /// <summary>Lưu ảnh vào wwwroot/uploads/{folder} với tên ngẫu nhiên, trả về đường dẫn tương đối.</summary>
    string Save(IFormFile file, string folder);

    /// <summary>Xóa file ảnh đã upload (bỏ qua nếu đường dẫn không nằm trong thư mục uploads).</summary>
    void Delete(string? imageUrl);
}

public class ImageStorage : IImageStorage
{
    private const string UploadRoot = "uploads";
    private const long MaxSize = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly IWebHostEnvironment _env;

    public ImageStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string? Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return null;
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext) || !file.ContentType.StartsWith("image/"))
        {
            return "Chỉ chấp nhận ảnh JPG, PNG, WEBP hoặc GIF.";
        }

        if (file.Length > MaxSize)
        {
            return "Ảnh tối đa 5 MB.";
        }

        return null;
    }

    public string Save(IFormFile file, string folder)
    {
        var directory = Path.Combine(_env.WebRootPath, UploadRoot, folder);
        Directory.CreateDirectory(directory);

        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        using (var stream = new FileStream(Path.Combine(directory, fileName), FileMode.Create))
        {
            file.CopyTo(stream);
        }

        return $"/{UploadRoot}/{folder}/{fileName}";
    }

    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith($"/{UploadRoot}/"))
        {
            return;
        }

        var root = Path.GetFullPath(Path.Combine(_env.WebRootPath, UploadRoot)) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(_env.WebRootPath, imageUrl.TrimStart('/')));

        if (path.StartsWith(root) && File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
