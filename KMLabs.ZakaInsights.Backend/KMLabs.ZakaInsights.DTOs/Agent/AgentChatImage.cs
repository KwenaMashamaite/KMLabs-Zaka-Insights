using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Represents an image supplied with a financial assistant message.
    /// </summary>
    public sealed record AgentChatImage : IValidatableObject
    {
        /// <summary>
        /// Maximum supported image size in bytes.
        /// </summary>
        public const int MaximumSizeInBytes = 4 * 1024 * 1024;

        private static readonly IReadOnlyDictionary<string, byte[][]> SupportedSignatures =
            new Dictionary<string, byte[][]>(StringComparer.OrdinalIgnoreCase)
            {
                ["image/png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
                ["image/jpeg"] = [[0xFF, 0xD8, 0xFF]],
                ["image/gif"] =
                [
                    [0x47, 0x49, 0x46, 0x38, 0x37, 0x61],
                    [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]
                ],
                ["image/webp"] = [[0x52, 0x49, 0x46, 0x46]]
            };

        /// <summary>
        /// Gets the customer-visible file name.
        /// </summary>
        [Required]
        [StringLength(255)]
        public string FileName { get; init; } = string.Empty;

        /// <summary>
        /// Gets the image media type.
        /// </summary>
        [Required]
        public string MediaType { get; init; } = string.Empty;

        /// <summary>
        /// Gets the image bytes sent to the financial assistant.
        /// </summary>
        [Required]
        [MinLength(1)]
        [MaxLength(MaximumSizeInBytes)]
        public byte[] Data { get; init; } = [];

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!SupportedSignatures.TryGetValue(MediaType, out var signatures))
            {
                yield return new ValidationResult(
                    "Attach a PNG, JPEG, WebP, or GIF image.",
                    [nameof(MediaType)]);
                yield break;
            }

            if (!signatures.Any(signature => Data.AsSpan().StartsWith(signature)))
            {
                yield return new ValidationResult(
                    "The attached image does not match its file type.",
                    [nameof(Data)]);
                yield break;
            }

            if (MediaType.Equals("image/webp", StringComparison.OrdinalIgnoreCase) &&
                (Data.Length < 12 || !Data.AsSpan(8, 4).SequenceEqual("WEBP"u8)))
            {
                yield return new ValidationResult(
                    "The attached image does not match its file type.",
                    [nameof(Data)]);
            }
        }

        /// <summary>
        /// Determines whether the supplied media type is supported for chat images.
        /// </summary>
        /// <param name="mediaType">The browser-reported media type.</param>
        /// <returns><see langword="true"/> when the media type is supported.</returns>
        public static bool IsSupportedMediaType(string? mediaType)
        {
            return mediaType is not null && SupportedSignatures.ContainsKey(mediaType);
        }
    }
}
