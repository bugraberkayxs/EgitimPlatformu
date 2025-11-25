

// Dosya Yolu: Models/Enums/CourseStatusFilterAdmin.cs
namespace EgitimPlatformu.Models.Enums // Eğer root namespace'iniz EgitimPlatformu ise
{
    public enum CourseStatusFilterAdmin
    {
        PublishedAndApproved,    // Yayında & Onaylı
        UnpublishedAndApproved,  // Yayında Değil & Onaylı
        PendingApproval,         // Onay Bekliyor (Yayında)
        NotApproved              // Onaylanmamış (Tümü)
        // İsterseniz bunlara [Display(Name="...")] attribute'ları ekleyebilirsiniz.
    }
}