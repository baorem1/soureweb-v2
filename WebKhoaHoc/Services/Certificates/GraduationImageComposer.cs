using SkiaSharp;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Services
{
    public interface IGraduationImageComposer
    {
        Task<string?> CreateAsync(string? avatar, CancellationToken cancellationToken = default);
        Task DeleteAsync(string? imageUrl);
    }

    public sealed class GraduationImageComposer : IGraduationImageComposer
    {
        private const int MaxAvatarBytes = 5 * 1024 * 1024;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<GraduationImageComposer> _logger;

        public GraduationImageComposer(
            IConfiguration configuration,
            IWebHostEnvironment environment,
            IHttpClientFactory httpClientFactory,
            ILogger<GraduationImageComposer> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<string?> CreateAsync(
            string? avatar,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(avatar))
            {
                return null;
            }

            var siteUrl = _configuration["FacebookPage:SiteUrl"]?.TrimEnd('/');
            if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var baseUri) ||
                baseUri.Scheme != Uri.UriSchemeHttps)
            {
                _logger.LogWarning(
                    "Không tạo được ảnh tốt nghiệp vì FacebookPage:SiteUrl chưa được cấu hình bằng HTTPS.");
                return null;
            }

            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var templatePath = Path.Combine(webRoot, "images", "anhtotnghiep.png");
            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException("Không tìm thấy khung ảnh tốt nghiệp.", templatePath);
            }

            var avatarBytes = string.Equals(
                    avatar,
                    ApplicationUser.DefaultAvatarUrl,
                    StringComparison.Ordinal)
                ? CreateDefaultAvatarBytes()
                : await ReadAvatarAsync(avatar, webRoot, cancellationToken);
            using var template = SKBitmap.Decode(templatePath)
                ?? throw new InvalidDataException("Không đọc được ảnh khung tốt nghiệp.");
            using var avatarBitmap = SKBitmap.Decode(avatarBytes)
                ?? throw new InvalidDataException("Ảnh đại diện không đúng định dạng ảnh được hỗ trợ.");

            if (template.Width < 1 || template.Height < 1 ||
                avatarBitmap.Width < 1 || avatarBitmap.Height < 1)
            {
                throw new InvalidDataException("Ảnh khung hoặc ảnh đại diện không có kích thước hợp lệ.");
            }

            var webImageDirectory = Path.Combine(webRoot, "uploads", "facebook-graduation");
            Directory.CreateDirectory(webImageDirectory);
            var fileName = $"{Guid.NewGuid():N}.png";
            var imagePath = Path.Combine(webImageDirectory, fileName);
            var temporaryPath = Path.Combine(webImageDirectory, $"{Guid.NewGuid():N}.tmp");

            try
            {
                using var frame = CreateTransparentFrame(template);
                using var composed = new SKBitmap(template.Info);
                using (var canvas = new SKCanvas(composed))
                using (var clip = new SKPath())
                {
                    canvas.Clear(SKColors.White);

                    var centerX = template.Width / 2f;
                    var centerY = template.Height / 2f;
                    var radius = Math.Min(template.Width, template.Height) * 0.38f;
                    clip.AddCircle(centerX, centerY, radius);
                    canvas.Save();
                    canvas.ClipPath(clip, SKClipOperation.Intersect, antialias: true);

                    var cropSize = Math.Min(avatarBitmap.Width, avatarBitmap.Height);
                    var source = new SKRect(
                        (avatarBitmap.Width - cropSize) / 2f,
                        (avatarBitmap.Height - cropSize) / 2f,
                        (avatarBitmap.Width + cropSize) / 2f,
                        (avatarBitmap.Height + cropSize) / 2f);
                    var destination = new SKRect(
                        centerX - radius,
                        centerY - radius,
                        centerX + radius,
                        centerY + radius);
                    canvas.DrawBitmap(
                        avatarBitmap,
                        source,
                        destination,
                        new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                        null);
                    canvas.Restore();
                    canvas.DrawBitmap(frame, 0, 0);
                }

                using var image = SKImage.FromBitmap(composed);
                using var encoded = image.Encode(SKEncodedImageFormat.Png, 100)
                    ?? throw new InvalidDataException("Không mã hóa được ảnh tốt nghiệp.");
                await File.WriteAllBytesAsync(temporaryPath, encoded.ToArray(), cancellationToken);
                File.Move(temporaryPath, imagePath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }

            var imageUrl = new Uri(baseUri, $"/uploads/facebook-graduation/{fileName}").AbsoluteUri;
            if (imageUrl.Length > 2048)
            {
                await DeleteAsync(imageUrl);
                _logger.LogWarning("Không tạo được ảnh tốt nghiệp vì FacebookPage:SiteUrl quá dài.");
                return null;
            }

            return imageUrl;
        }

        public Task DeleteAsync(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                return Task.CompletedTask;
            }

            var path = Uri.TryCreate(imageUrl, UriKind.Absolute, out var absoluteUri)
                ? absoluteUri.AbsolutePath
                : imageUrl;
            path = Uri.UnescapeDataString(path);
            const string generatedImagePrefix = "/uploads/facebook-graduation/";
            if (!path.StartsWith(generatedImagePrefix, StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _))
            {
                return Task.CompletedTask;
            }

            var webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var filePath = Path.Combine(webRoot, "uploads", "facebook-graduation", Path.GetFileName(path));
            try
            {
                File.Delete(filePath);
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "Could not delete temporary graduation image {ImagePath}.", filePath);
            }

            return Task.CompletedTask;
        }

        private async Task<byte[]> ReadAvatarAsync(
            string avatar,
            string webRoot,
            CancellationToken cancellationToken)
        {
            if (Uri.TryCreate(avatar, UriKind.Absolute, out var avatarUri) &&
                (avatarUri.Scheme == Uri.UriSchemeHttps || avatarUri.Scheme == Uri.UriSchemeHttp))
            {
                if (avatarUri.Scheme != Uri.UriSchemeHttps ||
                    !(avatarUri.Host.Equals("googleusercontent.com", StringComparison.OrdinalIgnoreCase) ||
                      avatarUri.Host.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException("Chỉ hỗ trợ ảnh đại diện HTTPS từ Google hoặc ảnh tải lên website.");
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, avatarUri);
                using var response = await _httpClientFactory
                    .CreateClient("GraduationAvatar")
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength > MaxAvatarBytes)
                {
                    throw new InvalidDataException("Ảnh đại diện vượt quá dung lượng cho phép.");
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await ReadLimitedAsync(stream, cancellationToken);
            }

            var relativePath = Uri.UnescapeDataString(avatar)
                .TrimStart('/', '\\')
                .Replace('/', Path.DirectorySeparatorChar);
            var rootPath = Path.GetFullPath(webRoot);
            var avatarPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
            var rootPrefix = rootPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!avatarPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(avatarPath))
            {
                throw new FileNotFoundException("Không tìm thấy ảnh đại diện trên website.", avatarPath);
            }

            var fileInfo = new FileInfo(avatarPath);
            if (fileInfo.Length > MaxAvatarBytes)
            {
                throw new InvalidDataException("Ảnh đại diện vượt quá dung lượng cho phép.");
            }

            return await File.ReadAllBytesAsync(avatarPath, cancellationToken);
        }

        private static async Task<byte[]> ReadLimitedAsync(
            Stream stream,
            CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + bytesRead > MaxAvatarBytes)
                {
                    throw new InvalidDataException("Ảnh đại diện vượt quá dung lượng cho phép.");
                }

                await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
            }

            return buffer.ToArray();
        }

        private static byte[] CreateDefaultAvatarBytes()
        {
            using var bitmap = new SKBitmap(256, 256);
            using (var canvas = new SKCanvas(bitmap))
            using (var backgroundPaint = new SKPaint
            {
                Color = new SKColor(232, 240, 248),
                IsAntialias = true
            })
            using (var silhouettePaint = new SKPaint
            {
                Color = new SKColor(67, 105, 145),
                IsAntialias = true
            })
            using (var silhouette = new SKPath())
            {
                canvas.Clear(SKColors.Transparent);
                canvas.DrawCircle(128, 128, 128, backgroundPaint);
                canvas.DrawCircle(128, 92, 40, silhouettePaint);
                silhouette.MoveTo(38, 244);
                silhouette.CubicTo(44, 184, 78, 154, 128, 154);
                silhouette.CubicTo(178, 154, 212, 184, 218, 244);
                silhouette.Close();
                canvas.DrawPath(silhouette, silhouettePaint);
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidDataException("Không mã hóa được ảnh đại diện mặc định.");
            return encoded.ToArray();
        }

        private static SKBitmap CreateTransparentFrame(SKBitmap template)
        {
            var width = template.Width;
            var height = template.Height;
            var centerX = width / 2;
            var centerY = height / 2;
            if (!IsWhite(template.GetPixel(centerX, centerY)))
            {
                throw new InvalidDataException("Không xác định được vùng tròn trắng trong khung tốt nghiệp.");
            }

            var visited = new bool[checked(width * height)];
            var component = new int[visited.Length];
            var head = 0;
            var tail = 0;
            var centerIndex = centerY * width + centerX;
            visited[centerIndex] = true;
            component[tail++] = centerIndex;

            while (head < tail)
            {
                var index = component[head++];
                var x = index % width;
                var y = index / width;

                AddWhiteNeighbor(index - 1, x > 0);
                AddWhiteNeighbor(index + 1, x + 1 < width);
                AddWhiteNeighbor(index - width, y > 0);
                AddWhiteNeighbor(index + width, y + 1 < height);
            }

            if (tail < visited.Length / 10)
            {
                throw new InvalidDataException("Không tìm thấy vùng ảnh đủ lớn bên trong khung tốt nghiệp.");
            }

            var frameInfo = new SKImageInfo(
                width,
                height,
                SKColorType.Rgba8888,
                SKAlphaType.Premul);
            var frame = new SKBitmap(frameInfo);
            using (var canvas = new SKCanvas(frame))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.DrawBitmap(template, 0, 0);
            }

            for (var index = 0; index < tail; index++)
            {
                frame.SetPixel(component[index] % width, component[index] / width, SKColors.Transparent);
            }

            return frame;

            void AddWhiteNeighbor(int index, bool isInBounds)
            {
                if (!isInBounds || visited[index])
                {
                    return;
                }

                visited[index] = true;
                if (IsWhite(template.GetPixel(index % width, index / width)))
                {
                    component[tail++] = index;
                }
            }
        }

        private static bool IsWhite(SKColor color) =>
            color.Alpha > 0 && color.Red >= 240 && color.Green >= 240 && color.Blue >= 240;
    }
}
