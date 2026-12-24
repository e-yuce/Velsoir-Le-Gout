namespace Project.Services
{
    /// <summary>Accepts an upload only when its content really is a JPEG, PNG or WebP image.</summary>
    public static class ImageUploads
    {
        private const long MaxBytes = 5 * 1024 * 1024;

        public const string Rule = "Image must be a JPEG, PNG or WebP file of at most 5 MB.";

        public static async Task<bool> IsImageAsync(IFormFile file) => await ExtensionAsync(file) != null;

        /// <summary>Saves under a new name in wwwroot/uploads and returns the URL. Check with IsImageAsync first.</summary>
        public static async Task<string> SaveAsync(IFormFile file, string webRoot, string folder)
        {
            string extension = await ExtensionAsync(file)
                ?? throw new InvalidOperationException("Not an image.");
            string directory = Path.Combine(webRoot, "uploads", folder);

            Directory.CreateDirectory(directory);

            string fileName = $"{Guid.NewGuid():N}{extension}";

            await using var target = new FileStream(Path.Combine(directory, fileName), FileMode.CreateNew);
            await file.CopyToAsync(target);

            return $"/uploads/{folder}/{fileName}";
        }

        // The file name and content type are only the sender's claim, so the first bytes decide.
        private static async Task<string?> ExtensionAsync(IFormFile file)
        {
            if (file.Length == 0 || file.Length > MaxBytes)
            {
                return null;
            }

            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            int read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
            ReadOnlySpan<byte> start = header.AsSpan(0, read);

            if (start.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            {
                return ".png";
            }

            if (start.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
            {
                return ".jpg";
            }

            if (start.Length == 12 && start.StartsWith("RIFF"u8) && start[8..].SequenceEqual("WEBP"u8))
            {
                return ".webp";
            }

            return null;
        }
    }
}
