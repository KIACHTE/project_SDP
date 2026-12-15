using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller for the AI Setup panel:
///   • Opened from the in-game pause menu (Esc → AI CONFIGURATION) through Show().
///   • Wires the Close button to hide the panel.
///   • Handles provider selection, API key entry, and connection test.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class AISetupPanelController : MonoBehaviour
{
    [Header("Panel window (opened from the pause menu, closed by its Close button)")]
    [SerializeField] private GameObject panelRoot;

    [Header("UI Bindings")]
    [SerializeField] private TMP_Dropdown dropdownProvider;
    [SerializeField] private TMP_InputField inputApiKey;
    [SerializeField] private TMP_InputField inputCustomModel;
    [SerializeField] private Button btnTestConnection;
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI textStatus;

    private bool isTesting;

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        PopulateProviderDropdown();

        if (inputApiKey != null)
        {
            inputApiKey.contentType = TMP_InputField.ContentType.Password;
            inputApiKey.ForceLabelUpdate();
        }

        // Panel starts hidden; the pause menu shows it.
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (btnTestConnection != null) btnTestConnection.onClick.AddListener(OnTestConnectionClicked);
        if (btnClose != null)          btnClose.onClick.AddListener(Hide);
    }

    private void OnDisable()
    {
        if (btnTestConnection != null) btnTestConnection.onClick.RemoveListener(OnTestConnectionClicked);
        if (btnClose != null)          btnClose.onClick.RemoveListener(Hide);
    }

    // -------------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------------

    public void Toggle() => SetVisible(panelRoot != null && !panelRoot.activeSelf);
    public void Show()   => SetVisible(true);
    public void Hide()   => SetVisible(false);
    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    private void SetVisible(bool visible)
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(visible);
            UiBlocker.Set(this, visible);
        }
    }

    private void PopulateProviderDropdown()
    {
        if (dropdownProvider == null) return;

        // option index == enum value, so only the shown text is upper-cased (menu style)
        var names = new List<string>();
        foreach (string n in Enum.GetNames(typeof(AIProvider))) names.Add(n.ToUpperInvariant());
        dropdownProvider.ClearOptions();
        dropdownProvider.AddOptions(names);
        dropdownProvider.value = 0;
        dropdownProvider.RefreshShownValue();
        dropdownProvider.onValueChanged.AddListener(_ => RefreshModelPlaceholder());
        RefreshModelPlaceholder();
    }

    /// <summary>The custom-model field shows the selected provider's default model as its placeholder.</summary>
    private void RefreshModelPlaceholder()
    {
        if (inputCustomModel == null || dropdownProvider == null) return;
        var placeholder = inputCustomModel.placeholder as TMP_Text;
        if (placeholder != null)
            placeholder.text = "default: " + ((AIProvider)dropdownProvider.value).GetDefaultModel();
    }

    private async void OnTestConnectionClicked()
    {
        if (isTesting) return;

        string key = inputApiKey != null ? inputApiKey.text : string.Empty;
        if (string.IsNullOrWhiteSpace(key))
        {
            SetStatus("Please enter an API key.");
            return;
        }

        AIServiceManager service  = EnsureServiceManager();
        AIProvider       provider = dropdownProvider != null ? (AIProvider)dropdownProvider.value : AIProvider.Groq;
        string           model    = inputCustomModel != null ? inputCustomModel.text : null;

        isTesting = true;
        if (btnTestConnection != null) btnTestConnection.interactable = false;
        SetStatus("Connecting...");

        try
        {
            service.Configure(provider, key, model);
            bool ok = await service.TestConnectionAsync();
            SetStatus(ok
                ? $" {service.LastTestResponse}"
                : string.IsNullOrWhiteSpace(service.LastError) ? "Connection failed." : service.LastError);
        }
        catch (Exception ex)
        {
            SetStatus($"Error: {ex.Message}");
        }
        finally
        {
            isTesting = false;
            if (btnTestConnection != null) btnTestConnection.interactable = true;
        }
    }

    private static AIServiceManager EnsureServiceManager()
    {
        if (AIServiceManager.Instance != null) return AIServiceManager.Instance;
        return new GameObject(nameof(AIServiceManager)).AddComponent<AIServiceManager>();
    }

    private void SetStatus(string message)
    {
        if (textStatus != null) textStatus.text = message;
    }
}
