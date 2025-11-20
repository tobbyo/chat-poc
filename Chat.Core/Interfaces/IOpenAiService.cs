namespace Chat.Core.Interfaces;

public interface IOpenAiService
{
    Task<string> GetChatCompletionAsync(string prompt);
}
