
using Chat.Api.Services;
using Chat.Core.Interfaces;
using Chat.Core.Models;

namespace Chat.Api.Endpoints;

public static class ChatbotEndpoints
{
    public static RouteGroupBuilder MapChatbot(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chatbot")
                       .WithTags("Chatbot");

        group.MapPost("/", HandleChatRequest)
             .WithName("Chatbot_Post")
             .WithSummary("Ask the AMI chatbot a question.")
             .WithDescription("Embeds the question (if available), runs hybrid search on Azure AI Search, and answers from the retrieved context only.")
             .Accepts<ChatRequest>("application/json")
             .Produces<ChatResponse>(StatusCodes.Status200OK)
             .ProducesValidationProblem();

        return group;
    }

    private static async Task<IResult> HandleChatRequest(
            ChatRequest request,
            IOpenAiService openAiService,
            IEmbeddingService embeddings,
            SearchService search,
            ILoggerFactory loggerFactory,
            CancellationToken ct)
    {
        var logger = loggerFactory.CreateLogger("Chat.Chatbot");

        if (string.IsNullOrWhiteSpace(request?.Question))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["question"] = ["Question is required."]
            });
        }

        logger.LogInformation("🔍 Query: {q}", request.Question);

        // 1) Embed the user query once (fallback to keyword if AOAI not available)
        float[]? qv = null;
        try
        {
            qv = await embeddings.EmbedAsync(request.Question, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Embedding failed; falling back to keyword-only search.");
        }

        // 2) Hybrid search against Azure AI Search
        var hits = await search.HybridAsync(request.Question, qv, k: 6, ct);

        if (hits.Length == 0)
        {
            return TypedResults.Ok(new ChatResponse
            {
                Answer = "Sorry, I couldn't find anything related to that in the indexed documents."
            });
        }

        //logger.LogInformation("🧠 Top Chunks Used (Count: {Count}):", hits.Length);
        //for (int i = 0; i < hits.Length; i++)
        //{
        //    logger.LogInformation("Chunk {Index}:\n{ChunkText}", i + 1, hits[i].Chunk);
        //}

        //logger.LogInformation("🔍 Searching for: {Question}", request.Question);

        var baseContext = "The AMI (Agreements Module Interface) system is used internally by the government for managing financial agreements, contributions, and procurement.";

        // 3) Build compact context from top chunks (you can trim to top 3 if you prefer)
        var context = string.Join("\n---\n", hits.Select(h => $"[{h.Title}] {h.Chunk}"));

        // 4) Compose final prompt for LLM (your existing OpenAI chat call)
        var prompt = $"""
            You are a helpful assistant answering strictly from the provided context.
            If the answer isn't in the context, reply: "Sorry, I don't know."
            Use the information below to answer the question.

            System Overview:
            {baseContext}

            Context:
            {context}

            Question: {request.Question}
            """;

        var answer = await openAiService.GetChatCompletionAsync(prompt);

        //logger.LogInformation("Top {n} hits used. First title: {t}", hits.Length, hits[0].Title);
        //logger.LogInformation("Final Prompt: {Prompt}", prompt);
        //logger.LogInformation("Answer: {Answer}", answer);

        return TypedResults.Ok(new ChatResponse { Answer = answer });
    }

}
