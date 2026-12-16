using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Agent
{
    public sealed record AgentChatRequest : IValidatableObject
    {
        /// <summary>
        /// Maximum number of images supported by one chat message.
        /// </summary>
        public const int MaximumImageCount = 3;

        /// <summary>
        /// The user's message to the agent. This may be empty when one or more images are supplied.
        /// </summary>
        public string Message { get; init; } = string.Empty;

        /// <summary>
        /// Gets the images for the financial assistant to inspect.
        /// </summary>
        public IReadOnlyList<AgentChatImage> Images { get; init; } = [];

        /// <summary>
        /// An opaque session identifier returned from a previous response.
        /// Pass null to start a new conversation.
        /// </summary>
        public string? SessionId { get; init; }

        /// <summary>Client-generated idempotency and interruption key for this message.</summary>
        public Guid? TurnId { get; init; }

        /// <inheritdoc />
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (TurnId == Guid.Empty)
            {
                yield return new ValidationResult("The turn identifier must not be empty.", [nameof(TurnId)]);
            }

            if (Images is null)
            {
                yield return new ValidationResult(
                    "Images must be supplied as a collection.",
                    [nameof(Images)]);
                yield break;
            }

            if (string.IsNullOrWhiteSpace(Message) && Images.Count == 0)
            {
                yield return new ValidationResult(
                    "Enter a message or attach an image.",
                    [nameof(Message), nameof(Images)]);
            }

            if (Images.Count > MaximumImageCount)
            {
                yield return new ValidationResult(
                    $"Attach no more than {MaximumImageCount} images per message.",
                    [nameof(Images)]);
            }
        }
    }
}
