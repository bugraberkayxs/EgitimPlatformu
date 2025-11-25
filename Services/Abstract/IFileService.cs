using Microsoft.AspNetCore.Http; // IFormFile için
using System.Threading.Tasks;

namespace EgitimPlatformu.Services.Abstract
{
    public enum FileType
    {
        CourseCoverImage,
        ProfilePicture,
        CourseVideo
    }

    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file, FileType fileType, string? existingFilePath = null);
        void DeleteFile(string filePath);
        // Task<string> SaveVideoAsync(IFormFile videoFile, string? existingFilePath = null);
        // Task<string> SaveImageAsync(IFormFile imageFile, string subFolder, string? existingFilePath = null);
    }
}