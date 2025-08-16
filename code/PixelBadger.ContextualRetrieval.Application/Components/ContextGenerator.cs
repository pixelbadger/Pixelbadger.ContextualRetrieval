using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel;
using PixelBadger.ContextualRetrieval.Domain.Services;

namespace PixelBadger.ContextualRetrieval.Application.Components;

/// <inheritdoc />
public class ContextGenerator : IContextGenerator
{
    private readonly IChatCompletionService _chatService;

    public ContextGenerator(IChatCompletionService chatService)
    {
        _chatService = chatService;
    }

    /// <inheritdoc />
    public async Task<string> GenerateAsync(string document, string chunk)
    {
        // Structure prompt to optimize for OpenAI's automatic prompt caching
        // Static content (document + instructions) comes first to maximize cache hits
        string systemMessage = $@"You are an expert at contextualizing document chunks for search retrieval. Your task is to provide succinct context for chunks within documents to improve their searchability.

<document>
{document}
</document>

Instructions: When given a chunk from the above document, provide a short succinct context to situate this chunk within the overall document for the purposes of improving search retrieval. Answer only with the succinct context and nothing else.";

        string userMessage = $@"Here is the chunk we want to situate within the whole document:

<chunk>
{chunk}
</chunk>

Provide the succinct context for this chunk:";

        // Use ChatHistory to structure the conversation properly for caching
        ChatHistory chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(systemMessage);
        chatHistory.AddUserMessage(userMessage);

        ChatMessageContent result = await _chatService.GetChatMessageContentAsync(chatHistory);
        return result.Content ?? "";
    }
}