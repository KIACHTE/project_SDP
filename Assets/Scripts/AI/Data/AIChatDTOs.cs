using System.Collections.Generic;

[System.Serializable]
public class ChatMessage
{
    public string role;    // "system" | "user" | "assistant"
    public string content; // Raw message payload
}

[System.Serializable]
public class ChatCompletionRequest
{
    public string model;
    public List<ChatMessage> messages = new List<ChatMessage>();
    public float temperature = 0.7f;
    public int max_tokens = 150;
}

[System.Serializable]
public class ChatCompletionResponse
{
    public List<Choice> choices;
}

[System.Serializable]
public class Choice
{
    public ChatMessage message;
}

[System.Serializable]
public class ChatApiErrorResponse
{
    public ChatApiErrorDetail error;
}

[System.Serializable]
public class ChatApiErrorDetail
{
    public string message;
    public string type;
    public string code;
}
