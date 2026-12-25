using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
 namespace ScientificClinics.Application.FileServices
{

    public class FileService:IFileService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;

        private readonly ILogger<FileService> _logger;

        public FileService(IWebHostEnvironment webHostEnvironment, ILogger<FileService> logger)
        {
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }
        private const long MaxBytes = 2 * 1024 * 1024;

        // Returns the stored file name (generated here, never the client's), or null when the file is refused.
        public string? UploadImage(IFormFile file, string FolderName)
        {
            try
            {
                if (file == null || file.Length == 0 || file.Length > MaxBytes)
                {
                    return null;
                }
                string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                using Stream input = file.OpenReadStream();
                var header = new byte[12];
                int read = input.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                if (read < header.Length || !LooksLike(extension, file.ContentType, header))
                {
                    return null;
                }

                string folder = Path.Combine(_webHostEnvironment.WebRootPath, "images", FolderName);
                Directory.CreateDirectory(folder);
                string name = Guid.NewGuid().ToString("N") + extension;
                using (FileStream output = System.IO.File.Create(Path.Combine(folder, name)))
                {
                    output.Write(header, 0, read);
                    input.CopyTo(output);
                }
                return name;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving an uploaded image failed.");
                return null;
            }
        }

        // Extension, declared content type and first bytes must all agree.
        private static bool LooksLike(string extension, string? contentType, byte[] h) => extension switch
        {
            ".jpg" or ".jpeg" => contentType == "image/jpeg" && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
            ".png" => contentType == "image/png" && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
            ".webp" => contentType == "image/webp" && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                       && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P',
            _ => false
        };

    }
}