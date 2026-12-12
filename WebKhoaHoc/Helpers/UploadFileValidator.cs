using System.IO.Compression;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace WebKhoaHoc.Helpers
{
    public static class UploadFileValidator
    {
        public const long MaxImageSize = 5 * 1024 * 1024;
        public const long MaxDocumentSize = 10 * 1024 * 1024;
        public const long MaxVideoSize = 500 * 1024 * 1024;

        public static async Task<ValidatedUpload> ValidateImageAsync(IFormFile file, long maxSize = MaxImageSize)
        {
            if (file.Length == 0)
                return ValidatedUpload.Invalid("Vui lòng chọn tệp ảnh không rỗng.");
            if (file.Length > maxSize)
                return ValidatedUpload.Invalid($"Ảnh vượt quá giới hạn {maxSize / (1024 * 1024)} MB.");

            var bytes = new byte[checked((int)file.Length)];
            try
            {
                await using var stream = file.OpenReadStream();
                await stream.ReadExactlyAsync(bytes);
            }
            catch (EndOfStreamException)
            {
                return ValidatedUpload.Invalid("Không thể đọc tệp ảnh đã chọn.");
            }

            var (contentType, extension) = DetectImageType(bytes);
            if (contentType == null)
                return ValidatedUpload.Invalid("Tệp không phải ảnh JPEG, PNG hoặc WebP hợp lệ.");

            var suppliedContentType = NormalizeContentType(file.ContentType);
            var suppliedExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var extensionMatches = contentType switch
            {
                "image/jpeg" => suppliedExtension is ".jpg" or ".jpeg",
                "image/png" => suppliedExtension == ".png",
                "image/webp" => suppliedExtension == ".webp",
                _ => false
            };

            if (!extensionMatches || suppliedContentType != contentType)
                return ValidatedUpload.Invalid("Định dạng ảnh không khớp. Chỉ hỗ trợ JPEG, PNG hoặc WebP.");

            return ValidatedUpload.Valid(bytes, extension, contentType);
        }

        public static async Task<ValidatedUpload> ValidateDocumentAsync(IFormFile file)
        {
            if (file.Length == 0)
                return ValidatedUpload.Invalid("Vui lòng chọn tệp tài liệu không rỗng.");
            if (file.Length > MaxDocumentSize)
                return ValidatedUpload.Invalid("Mỗi tài liệu chỉ được tối đa 10 MB.");

            var bytes = new byte[checked((int)file.Length)];
            try
            {
                await using var stream = file.OpenReadStream();
                await stream.ReadExactlyAsync(bytes);
            }
            catch (EndOfStreamException)
            {
                return ValidatedUpload.Invalid("Không thể đọc tệp tài liệu đã chọn.");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var contentType = NormalizeContentType(file.ContentType);

            if (extension == ".pdf" && contentType == "application/pdf" &&
                bytes.Length >= 5 && Encoding.ASCII.GetString(bytes, 0, 5) == "%PDF-")
                return ValidatedUpload.Valid(bytes, extension, contentType);

            var officeType = extension switch
            {
                ".docx" => ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "word/document.xml",
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"),
                ".xlsx" => ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xl/workbook.xml",
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
                ".pptx" => ("application/vnd.openxmlformats-officedocument.presentationml.presentation", "ppt/presentation.xml",
                    "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml"),
                _ => (null, null, null)
            };

            if (officeType.Item1 != null &&
                contentType == officeType.Item1 &&
                IsOfficeDocument(bytes, officeType.Item2!, officeType.Item3!))
                return ValidatedUpload.Valid(bytes, extension, contentType);

            return ValidatedUpload.Invalid("Chỉ hỗ trợ tài liệu PDF, DOCX, XLSX hoặc PPTX hợp lệ.");
        }

        public static async Task<ValidatedUpload> ValidateVideoAsync(IFormFile file, long maxSize = MaxVideoSize)
        {
            if (file.Length == 0)
                return ValidatedUpload.Invalid("Vui lòng chọn tệp video không rỗng.");
            if (file.Length > maxSize)
                return ValidatedUpload.Invalid($"Video vượt quá giới hạn {maxSize / (1024 * 1024)} MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var contentType = NormalizeContentType(file.ContentType);
            var isSupported = (extension, contentType) switch
            {
                (".mp4", "video/mp4") => true,
                (".webm", "video/webm") => true,
                (".ogv", "video/ogg") => true,
                _ => false
            };

            if (!isSupported)
                return ValidatedUpload.Invalid("Chỉ hỗ trợ video MP4, WebM hoặc OGG hợp lệ.");

            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            var bytesRead = await stream.ReadAsync(header);
            var hasValidSignature = extension switch
            {
                ".mp4" => bytesRead >= 8 && Encoding.ASCII.GetString(header, 4, 4) == "ftyp",
                ".webm" => bytesRead >= 4 && header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
                ".ogv" => bytesRead >= 4 && Encoding.ASCII.GetString(header, 0, 4) == "OggS",
                _ => false
            };

            return hasValidSignature
                ? ValidatedUpload.Valid(Array.Empty<byte>(), extension, contentType)
                : ValidatedUpload.Invalid("Nội dung tệp không khớp với định dạng video đã chọn.");
        }

        public static async Task<string> SaveAsync(ValidatedUpload upload, string directory)
        {
            Directory.CreateDirectory(directory);
            var fileName = Guid.NewGuid().ToString("N") + upload.Extension;
            await File.WriteAllBytesAsync(Path.Combine(directory, fileName), upload.Bytes!);
            return fileName;
        }

        public static async Task<string> SaveVideoAsync(IFormFile file, string directory, string extension)
        {
            Directory.CreateDirectory(directory);
            var fileName = Guid.NewGuid().ToString("N") + extension;
            await using var target = File.Create(Path.Combine(directory, fileName));
            await file.CopyToAsync(target);
            return fileName;
        }

        public static (string? ContentType, string Extension) DetectImageType(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                return ("image/jpeg", ".jpg");

            if (bytes.Length >= 8 &&
                bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
                return ("image/png", ".png");

            if (bytes.Length >= 12 &&
                Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" &&
                Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP")
                return ("image/webp", ".webp");

            return (null, "");
        }

        private static string NormalizeContentType(string? contentType) =>
            contentType?.Split(';', 2)[0].Trim().ToLowerInvariant() ?? "";

        private static bool IsOfficeDocument(byte[] bytes, string requiredEntry, string requiredContentType)
        {
            if (bytes.Length < 4 || bytes[0] != 0x50 || bytes[1] != 0x4B ||
                bytes[2] != 0x03 || bytes[3] != 0x04)
                return false;

            try
            {
                using var stream = new MemoryStream(bytes, writable: false);
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                var contentTypes = archive.GetEntry("[Content_Types].xml");
                if (contentTypes == null || contentTypes.Length > 1024 * 1024 ||
                    archive.GetEntry(requiredEntry) == null)
                    return false;

                using var contentStream = contentTypes.Open();
                using var reader = new StreamReader(contentStream, Encoding.UTF8);
                return reader.ReadToEnd().Contains(requiredContentType, StringComparison.Ordinal);
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }
    }

    public sealed record ValidatedUpload(bool IsValid, byte[]? Bytes, string Extension, string? ContentType, string? Error)
    {
        public static ValidatedUpload Valid(byte[] bytes, string extension, string contentType) =>
            new(true, bytes, extension, contentType, null);

        public static ValidatedUpload Invalid(string error) =>
            new(false, null, "", null, error);
    }
}
