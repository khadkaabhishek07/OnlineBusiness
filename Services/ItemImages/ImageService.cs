using InventoryManagement.DTOs.ItemImages;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InventoryManagement.Services.ItemImages
{
    public class ImageService : IImageService
    {
        private readonly HttpClient _httpClient;
        private const string ImgbbApiKey = "0243c3e33d80257e55665b4642334aad";
        private const string ImgbbApiUrl = "https://api.imgbb.com/1/upload";

        public ImageService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<ItemImageDto> UploadImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                throw new ArgumentException("Image file is null or empty");
            }

            try
            {
                using var memoryStream = new MemoryStream();
                await imageFile.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();
                var base64Image = Convert.ToBase64String(fileBytes);

                var content = new MultipartFormDataContent
                {
                    { new StringContent(base64Image), "image" }
                };

                var response = await _httpClient.PostAsync($"{ImgbbApiUrl}?key={ImgbbApiKey}", content);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var imgbbResponse = JsonSerializer.Deserialize<ImgbbResponse>(responseContent, options);

                if (imgbbResponse?.Data == null)
                {
                    throw new InvalidOperationException("Invalid response from image upload service");
                }

                return new ItemImageDto
                {
                    ImageUrl = imgbbResponse.Data.Url,
                    ThumbnailUrl = imgbbResponse.Data.Thumb?.Url ?? imgbbResponse.Data.Url,
                    DisplayUrl = imgbbResponse.Data.DisplayUrl,
                    DeleteUrl = imgbbResponse.Data.DeleteUrl,
                    IsPrimary = false,
                    UploadedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                // Optionally log the exception
                throw new InvalidOperationException("Failed to upload image", ex);
            }
        }

        public async Task DeleteImage(string deleteUrl)
        {
            var response = await _httpClient.GetAsync(deleteUrl);
            response.EnsureSuccessStatusCode();
        }

        private class ImgbbResponse
        {
            [JsonPropertyName("data")]
            public ImgbbData Data { get; set; }

            [JsonPropertyName("success")]
            public bool Success { get; set; }

            [JsonPropertyName("status")]
            public int Status { get; set; }
        }

        private class ImgbbData
        {
            [JsonPropertyName("url")]
            public string Url { get; set; }

            [JsonPropertyName("thumb")]
            public ImgbbImage Thumb { get; set; }

            [JsonPropertyName("display_url")]
            public string DisplayUrl { get; set; }

            [JsonPropertyName("delete_url")]
            public string DeleteUrl { get; set; }
        }

        private class ImgbbImage
        {
            [JsonPropertyName("url")]
            public string Url { get; set; }
        }
    }
}
