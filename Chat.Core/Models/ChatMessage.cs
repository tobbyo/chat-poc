namespace Chat.Core.Models;

public class ChatMessage
{
    public ChatRole Role { get; set; }
    public string Text { get; set; } = string.Empty;
}
