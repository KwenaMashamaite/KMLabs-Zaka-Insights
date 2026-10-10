using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Models
{
    /// <summary>
    /// Represents an image attached to a message in the active chat conversation.
    /// </summary>
    internal sealed class ChatImageAttachment
    {
        /// <summary>
        /// Creates an attachment from its customer-visible metadata and optional bytes.
        /// </summary>
        /// <param name="fileName">The safe file name shown in chat.</param>
        /// <param name="mediaType">The image media type.</param>
        /// <param name="data">The image bytes, or null when only restored metadata is available.</param>
        public ChatImageAttachment(string fileName, string mediaType, byte[]? data)
        {
            FileName = fileName;
            MediaType = mediaType;
            Data = data;
        }

        /// <summary>
        /// Gets the safe file name shown in chat.
        /// </summary>
        public string FileName { get; }

        /// <summary>
        /// Gets the image media type.
        /// </summary>
        public string MediaType { get; }

        /// <summary>
        /// Gets the image bytes while they are available in the active browser session.
        /// </summary>
        public byte[]? Data { get; }

        /// <summary>
        /// Gets a browser-renderable data URL when image bytes are available.
        /// </summary>
        public string? DataUrl => Data is null
            ? null
            : $"data:{MediaType};base64,{Convert.ToBase64String(Data)}";

        /// <summary>
        /// Converts this attachment to the API request contract when bytes are available.
        /// </summary>
        /// <returns>The API image contract, or null for metadata-only restored attachments.</returns>
        public AgentChatImage? ToRequest()
        {
            if (Data is null)
            {
                return null;
            }

            return new AgentChatImage
            {
                FileName = FileName,
                MediaType = MediaType,
                Data = Data
            };
        }
    }
}
