using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting; // IWebHostEnvironment için
using System;
using System.IO; // Path, File işlemleri için
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Concrete
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly string _baseImageFolder = "images";
        private readonly string _courseCoverSubFolder = "course_covers";
        private readonly string _profilePictureSubFolder = "profile_pictures";
        private readonly string _baseVideoFolder = "videos";
        private readonly string _courseVideoSubFolder = "course_videos"; // Videolar için ayrı bir alt klasör daha

        public FileService(IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<string> SaveFileAsync(IFormFile file, FileType fileType, string? existingFilePath = null)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("Dosya boş veya geçersiz.", nameof(file));
            }

            // ... (kodun geri kalanı sizin paylaştığınız gibi, burada bir değişiklik önermiyorum) ...
            // ... (dosya yolu oluşturma, kaydetme vb.) ...

            string wwwRootPath = _webHostEnvironment.WebRootPath;
            string subFolder;
            string baseFolder;

            switch (fileType)
            {
                case FileType.CourseCoverImage:
                    baseFolder = _baseImageFolder;
                    subFolder = _courseCoverSubFolder;
                    break;
                case FileType.ProfilePicture:
                    baseFolder = _baseImageFolder;
                    subFolder = _profilePictureSubFolder;
                    break;
                case FileType.CourseVideo:
                    baseFolder = _baseVideoFolder;
                    subFolder = _courseVideoSubFolder;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(fileType), "Desteklenmeyen dosya tipi.");
            }

            if (!string.IsNullOrEmpty(existingFilePath))
            {
                var fullExistingPath = Path.Combine(wwwRootPath, existingFilePath.TrimStart('/', '\\'));
                if (File.Exists(fullExistingPath))
                {
                    try
                    {
                        File.Delete(fullExistingPath);
                    }
                    catch (Exception ex) // Daha genel bir catch
                    {
                        // Loglama yapılmalı (ILogger inject edilerek)
                        Console.WriteLine($"Eski dosya '{fullExistingPath}' silinirken hata oluştu: {ex.Message}");
                        // Bu hatanın ana işlemi durdurmaması için yutulabilir veya loglanıp devam edilebilir.
                    }
                }
            }

            string targetFolder = Path.Combine(wwwRootPath, baseFolder, subFolder);
            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder); // İzin sorunları burada da olabilir.
            }

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            string filePath = Path.Combine(targetFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }
            return Path.Combine("/", baseFolder, subFolder, uniqueFileName).Replace("\\", "/");
        }

        public void DeleteFile(string? filePath)        
        {
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }
            string wwwRootPath = _webHostEnvironment.WebRootPath;
            var relativePath = filePath.TrimStart('/', '\\');
            string fullPath = Path.Combine(wwwRootPath, relativePath);

            if (File.Exists(fullPath))
            {
                try
                {
                    File.Delete(fullPath);
                }
                catch (Exception ex) // Sadece IOException yerine genel Exception yakala
                {
                    // Loglama yapılmalı (ILogger inject edilerek)
                    Console.WriteLine($"Dosya '{fullPath}' silinirken hata: {ex.Message}");
                    // Hata durumunda ne yapılacağına karar verilmeli.
                    // Belki de bu hatayı yukarıya fırlatmak daha iyidir, böylece çağıran kısım haberdar olur.
                    // throw; // Ya da loglayıp devam et.
                }
            }
            else
            {
                Console.WriteLine($"Silinecek dosya bulunamadı: {fullPath}");
            }
        }

        
    }
}