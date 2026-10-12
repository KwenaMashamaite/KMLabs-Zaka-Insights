using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent
{
    /// <summary>
    /// Requests a customer-selected title for a retained AI conversation.
    /// </summary>
    public sealed record UpdateAgentChatSessionTitleRequest
    {
        /// <summary>
        /// Gets the non-empty customer-visible title that replaces the generated title.
        /// </summary>
        [Required]
        [StringLength(70, MinimumLength = 1)]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Enter a chat title.")]
        public required string Title { get; init; }
    }
}
