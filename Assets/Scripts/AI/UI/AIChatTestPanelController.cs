using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Runtime controller for the quick AI chat test menu.
/// Attach to an always-active root GameObject so pressing the T key toggles the menu,
/// and wire panelRoot to the window container that starts hidden.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class AIChatTestPanelController : MonoBehaviour
{
    private static readonly Color StatusIdleColor    = new Color(0.60f, 0.64f, 0.71f, 1.00f);
    private static readonly Color StatusPendingColor = new Color(0.38f, 0.65f, 0.98f, 1.00f);
    private static readonly Color StatusSuccessColor = new Color(0.29f, 0.87f, 0.50f, 1.00f);
    private static readonly Color StatusErrorColor   = new Color(0.97f, 0.44f, 0.44f, 1.00f);

    [Header("Panel window (toggled by T key / Close button)")]
    [SerializeField] private GameObject panelRoot;

    [Header("UI Bindings")]
    [SerializeField] private TMP_InputField inputMessage;
    [SerializeField] private UnityEngine.UI.Button btnSend;
    [SerializeField] private UnityEngine.UI.Button btnClose;
    [SerializeField] private TextMeshProUGUI textResponse;
    [SerializeField] private TextMeshProUGUI textStatus;
    [SerializeField] private TextMeshProUGUI textProviderBadge;
    [SerializeField] private UnityEngine.UI.ScrollRect responseScrollRect;

    private bool isSending;

    private void Awake()
    {
        if (inputMessage != null)
        {
            inputMessage.lineType = TMP_InputField.LineType.MultiLineSubmit;
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        RefreshIdleStatus();
    }

    private void OnEnable()
    {
        if (btnSend != null)      btnSend.onClick.AddListener(OnSendClicked);
        if (btnClose != null)     btnClose.onClick.AddListener(Hide);
        if (inputMessage != null) inputMessage.onSubmit.AddListener(OnInputSubmitted);
    }

    private void OnDisable()
    {
        if (btnSend != null)      btnSend.onClick.RemoveListener(OnSendClicked);
        if (btnClose != null)     btnClose.onClick.RemoveListener(Hide);
        if (inputMessage != null) inputMessage.onSubmit.RemoveListener(OnInputSubmitted);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        // Avoid toggling while the user is typing inside any input field (e.g. typing 't'),
        // and while another in-game window (pause menu, AI setup) is open.
        if (IsAnyInputFieldFocused()) return;
        if (!IsVisible && UiBlocker.IsOpen) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        if (panelRoot == null) return;
        SetVisible(!panelRoot.activeSelf);
    }

    public void Show() => SetVisible(true);

    public void Hide() => SetVisible(false);

    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

    public void SendCurrentMessage()
    {
        _ = SendCurrentMessageAsync();
    }

    private void SetVisible(bool visible)
    {
        if (panelRoot == null) return;

        panelRoot.SetActive(visible);
        UiBlocker.Set(this, visible);

        if (visible)
        {
            if (!isSending)
            {
                RefreshIdleStatus();
            }
        }
        else if (EventSystem.current != null &&
                 EventSystem.current.currentSelectedGameObject != null &&
                 EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void OnSendClicked()
    {
        SendCurrentMessage();
    }

    private void OnInputSubmitted(string submittedText)
    {
        SendCurrentMessage();
    }

    private async Task SendCurrentMessageAsync()
    {
        if (isSending) return;

        string prompt = inputMessage != null ? inputMessage.text : string.Empty;
        if (string.IsNullOrWhiteSpace(prompt))
        {
            SetStatus("Please write a message before sending.", StatusErrorColor);
            return;
        }

        AIServiceManager service = FindServiceManager();
        if (service == null || !service.IsConfigured)
        {
            UpdateProviderBadge(service);
            SetStatus("Not connected: press Tab to enter an API key and test connection first.", StatusErrorColor);
            return;
        }

        isSending = true;
        if (btnSend != null) btnSend.interactable = false;

        UpdateProviderBadge(service);
        SetStatus($"Sending message to {service.CurrentProvider} ({service.ActiveModel})...", StatusPendingColor);

        List<ChatMessage> conversation = new List<ChatMessage>
        {
            new ChatMessage { role = "user", content = prompt.Trim() }
        };

        try
        {
            string reply = await service.SendChatRequestAsync(conversation);

            if (this == null) return;

            SetResponse(string.IsNullOrEmpty(reply) ? "(Empty response received from AI.)" : reply);
            SetStatus($"Response received from {service.CurrentProvider} ({service.ActiveModel}).", StatusSuccessColor);
        }
        catch (Exception ex)
        {
            if (this == null) return;

            string msg = string.IsNullOrWhiteSpace(ex.Message) ? "Unknown error while contacting AI." : ex.Message;
            if (!msg.StartsWith("Error", StringComparison.OrdinalIgnoreCase) &&
                !msg.StartsWith("Network Error", StringComparison.OrdinalIgnoreCase))
            {
                msg = $"Error: {msg}";
            }

            SetStatus(msg, StatusErrorColor);
        }
        finally
        {
            if (this != null)
            {
                isSending = false;
                if (btnSend != null) btnSend.interactable = true;
            }
        }
    }

    private void RefreshIdleStatus()
    {
        AIServiceManager service = FindServiceManager();
        UpdateProviderBadge(service);

        if (service != null && service.IsConfigured)
        {
            SetStatus($"Ready — Connected to {service.CurrentProvider} ({service.ActiveModel}).", StatusSuccessColor);
        }
        else
        {
            SetStatus("Not connected yet — press Tab to configure your API key first.", StatusIdleColor);
        }
    }

    private void UpdateProviderBadge(AIServiceManager service)
    {
        if (textProviderBadge == null) return;

        if (service != null && service.IsConfigured)
        {
            textProviderBadge.text = $"{service.CurrentProvider} · {service.ActiveModel}";
            textProviderBadge.color = StatusSuccessColor;
        }
        else
        {
            textProviderBadge.text = "Not Configured";
            textProviderBadge.color = StatusIdleColor;
        }
    }

    private void SetResponse(string message)
    {
        if (textResponse == null) return;

        textResponse.text = message;
        if (responseScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            responseScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void SetStatus(string message, Color color)
    {
        if (textStatus == null) return;

        textStatus.text = message;
        textStatus.color = color;
    }

    private static AIServiceManager FindServiceManager()
    {
        if (AIServiceManager.Instance != null) return AIServiceManager.Instance;
        return FindFirstObjectByType<AIServiceManager>();
    }

    private static bool IsAnyInputFieldFocused()
    {
        EventSystem es = EventSystem.current;
        if (es == null || es.currentSelectedGameObject == null) return false;

        TMP_InputField tmpField = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
        if (tmpField != null && tmpField.isFocused) return true;

        UnityEngine.UI.InputField legacyField = es.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
        return legacyField != null && legacyField.isFocused;
    }
}
