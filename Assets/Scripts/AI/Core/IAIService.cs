using System.Collections.Generic;
using System.Threading.Tasks;

public interface IAIService
{
    bool IsConfigured { get; }
    void Configure(AIProvider provider, string apiKey, string overrideModel = null);
    Task<string> SendChatRequestAsync(List<ChatMessage> conversation);
    Task<bool> TestConnectionAsync();
}
