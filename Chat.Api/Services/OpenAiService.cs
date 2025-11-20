using Chat.Core.Interfaces;
using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;

namespace Chat.Api.Services;

public class OpenAiService: IOpenAiService
{
    private readonly HttpClient _httpClient;
    //private readonly string _apiKey;
    private readonly ChatClient _chatClient;

    public OpenAiService(IConfiguration config)
    {
        _httpClient = new HttpClient();
        //_apiKey = config["OpenAI:ApiKey"];
        //_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

        var endpoint = new Uri(config["OpenAI:Endpoint"]!);
        var apiKey = new AzureKeyCredential(config["OpenAI:ApiKey"]!);
        var deployment = config["OpenAI:ChatDeployment"]!;

        var azureClient = new AzureOpenAIClient(endpoint, apiKey);
        _chatClient = azureClient.GetChatClient(deployment);
    }

    public async Task<string> GetChatCompletionAsync(string prompt)
    {
        var options = new ChatCompletionOptions
        {
            MaxOutputTokenCount = 800,
            Temperature = 0.2f,
            TopP = 1.0f
        };

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage("You are an expert assistant for AMI (Agreements Module Interface) " +
                "— an internal government financial system. Only answer from context."),
            new UserChatMessage(prompt)
        };

        var response = await _chatClient.CompleteChatAsync(messages, options);
        return response.Value.Content[0].Text ?? "No response.";
    }
}
