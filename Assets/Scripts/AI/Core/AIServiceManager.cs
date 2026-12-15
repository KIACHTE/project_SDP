using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Persistent singleton service that executes OpenAI-compatible chat completion requests via UnityWebRequest.
/// </summary>
public class AIServiceManager : MonoBehaviour, IAIService
{
    public static AIServiceManager Instance { get; private set; }

    [SerializeField] private int requestTimeoutSeconds = 30;
    [SerializeField] private float defaultTemperature = 0.7f;
    [SerializeField] private int defaultMaxTokens = 150;

    private AIProvider currentProvider;
    private string apiKey;
    private string endpointUrl;
    private string activeModel;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(apiKey) &&
        !string.IsNullOrWhiteSpace(endpointUrl) &&
        !string.IsNullOrWhiteSpace(activeModel);

    public AIProvider CurrentProvider => currentProvider;
    public string ActiveModel => activeModel;
    public string LastTestResponse { get; private set; }
    public string LastError { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Configure(AIProvider provider, string apiKey, string overrideModel = null)
    {
        currentProvider = provider;
        this.apiKey = apiKey != null ? apiKey.Trim() : string.Empty;
        endpointUrl = provider.GetEndpointUrl();
        activeModel = string.IsNullOrWhiteSpace(overrideModel)
            ? provider.GetDefaultModel()
            : overrideModel.Trim();
        LastError = null;
    }

    public async Task<string> SendChatRequestAsync(List<ChatMessage> conversation)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("AIServiceManager is not configured. Call Configure() with a valid API key first.");
        }

        if (conversation == null || conversation.Count == 0)
        {
            throw new ArgumentException("Conversation must contain at least one message.", nameof(conversation));
        }

        ChatCompletionRequest payload = new ChatCompletionRequest
        {
            model = activeModel,
            messages = conversation,
            temperature = defaultTemperature,
            max_tokens = defaultMaxTokens
        };

        string requestJson = JsonUtility.ToJson(payload);
        byte[] bodyBytes = Encoding.UTF8.GetBytes(requestJson);

        using (UnityWebRequest request = new UnityWebRequest(endpointUrl, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyBytes);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Mathf.Max(1, requestTimeoutSeconds);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            UnityWebRequestAsyncOperation op = request.SendWebRequest();
            while (!op.isDone)
            {
                await Task.Yield();
            }

            string responseBody = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = BuildHttpErrorMessage(request, responseBody);
                LastError = errorMessage;
                throw new Exception(errorMessage);
            }

            return ParseResponseContent(responseBody);
        }
    }

    public async Task<bool> TestConnectionAsync()
    {
        LastTestResponse = null;
        LastError = null;

        List<ChatMessage> pingPrompt = new List<ChatMessage>
        {
            new ChatMessage { role = "system", content = "You are a connection test assistant. Reply briefly." },
            new ChatMessage { role = "user", content = "Ping" }
        };

        try
        {
            string reply = await SendChatRequestAsync(pingPrompt);
            LastTestResponse = reply;
            return true;
        }
        catch (Exception ex)
        {
            if (string.IsNullOrEmpty(LastError))
            {
                LastError = ex.Message;
            }
            return false;
        }
    }

    private string ParseResponseContent(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            LastError = "Error: Empty response received from AI provider.";
            throw new Exception(LastError);
        }

        ChatCompletionResponse parsed;
        try
        {
            parsed = JsonUtility.FromJson<ChatCompletionResponse>(responseBody);
        }
        catch (Exception ex)
        {
            LastError = $"Error: Failed to parse JSON response ({ex.Message}).";
            throw new Exception(LastError, ex);
        }

        if (parsed == null || parsed.choices == null || parsed.choices.Count == 0 || parsed.choices[0].message == null)
        {
            LastError = "Error: Response JSON did not contain any completion choices.";
            throw new Exception(LastError);
        }

        return parsed.choices[0].message.content ?? string.Empty;
    }

    private static string BuildHttpErrorMessage(UnityWebRequest request, string responseBody)
    {
        string detail = request.error;

        if (!string.IsNullOrWhiteSpace(responseBody))
        {
            try
            {
                ChatApiErrorResponse apiError = JsonUtility.FromJson<ChatApiErrorResponse>(responseBody);
                if (apiError != null && apiError.error != null && !string.IsNullOrWhiteSpace(apiError.error.message))
                {
                    detail = apiError.error.message;
                }
            }
            catch
            {
                // Fall back to UnityWebRequest.error when response body is not OpenAI error JSON.
            }
        }

        if (request.responseCode > 0)
        {
            return $"Error {request.responseCode}: {detail}";
        }

        return $"Network Error: {detail}";
    }
}
