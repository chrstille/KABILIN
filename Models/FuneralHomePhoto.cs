using System.ComponentModel.DataAnnotations;

namespace KABILIN.Models
{
    /// <summary>A cover photo of a funeral home. The file itself lives in IFileStorage.</summary>
    public class FuneralHomePhoto
    {
        [Key]
        public int PhotoID { get; set; }

        public int FuneralID { get; set; }

        [Required]
        [MaxLength(255)]
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Random server-side file name; the original name is never used on disk.</summary>
        [Required]
        [MaxLength(80)]
        public string StoredFileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ContentType { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public FuneralHome? FuneralHome { get; set; }
    }
}
