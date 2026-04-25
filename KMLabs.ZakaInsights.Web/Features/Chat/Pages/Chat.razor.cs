using Microsoft.AspNetCore.Components.Web;

namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages
{
    public partial class Chat
    {
        private readonly List<ChatMessage> messages =
        [
            new(false, "Hi, I am your ZakaInsights assistant. Ask me anything about your finances."),
            new(true, "What changed this month?"),
            new(false, "Once your statements are imported, I will answer using your own financial context.")
        ];

        private string? draftMessage;

        private void SendMessage()
        {
            if (string.IsNullOrWhiteSpace(draftMessage))
            {
                return;
            }

            var message = draftMessage.Trim();
            messages.Add(new ChatMessage(true, message));
            messages.Add(new ChatMessage(false, "Once your statements are available, I will connect that question to your financial activity."));
            draftMessage = null;
        }

        private void HandleKeyDown(KeyboardEventArgs args)
        {
            if (args.Key == "Enter")
            {
                SendMessage();
            }
        }

        private sealed record ChatMessage(bool IsUser, string Text);
    }
}
