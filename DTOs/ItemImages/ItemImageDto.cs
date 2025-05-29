namespace InventoryManagement.DTOs.ItemImages
{
    public class ItemImageDto
    {
        public Guid Id { get; set; }
        public string ImageUrl { get; set; }
        public string ThumbnailUrl { get; set; }
        public string DisplayUrl { get; set; }
        public string DeleteUrl { get; set; }
        public bool IsPrimary { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}
