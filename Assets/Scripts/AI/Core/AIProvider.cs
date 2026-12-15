using System;

public enum AIProvider
{
    Groq,
    Gemini,
    OpenAI
}

/// <summary>
/// Maps each supported AIProvider to its OpenAI-compatible chat completions endpoint and default model.
/// </summary>
public static class AIProviderProfiles
{
    public static string GetEndpointUrl(this AIProvider provider)
    {
        switch (provider)
        {
            case AIProvider.Groq:
                return "https://api.groq.com/openai/v1/chat/completions";
            case AIProvider.Gemini:
                return "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
            case AIProvider.OpenAI:
                return "https://api.openai.com/v1/chat/completions";
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported AI provider.");
        }
    }

    public static string GetDefaultModel(this AIProvider provider)
    {
        switch (provider)
        {
            case AIProvider.Groq:
                return "llama-3.1-8b-instant";
            case AIProvider.Gemini:
                return "gemini-3.5-flash-lite";
            case AIProvider.OpenAI:
                return "gpt-4o-mini";
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported AI provider.");
        }
    }
}
