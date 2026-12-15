// AgentScripts/BuildAIChatTestPanel.cs
// Run via: unity command script run --file AgentScripts/BuildAIChatTestPanel.cs --entry BuildAIChatTestPanel.All
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public static class BuildAIChatTestPanel
{
    static readonly Color BgBackdrop   = new Color(0.02f, 0.03f, 0.05f, 0.68f);
    static readonly Color BgPanel      = new Color(0.09f, 0.10f, 0.14f, 0.98f);
    static readonly Color BgWell       = new Color(0.06f, 0.07f, 0.10f, 1.00f);
    static readonly Color BgInput      = new Color(0.12f, 0.14f, 0.19f, 1.00f);
    static readonly Color BorderColor  = new Color(0.20f, 0.24f, 0.33f, 1.00f);
    static readonly Color InputBorder  = new Color(0.26f, 0.31f, 0.44f, 1.00f);
    static readonly Color SepColor     = new Color(0.18f, 0.21f, 0.29f, 1.00f);
    static readonly Color AccentBlue   = new Color(0.18f, 0.51f, 0.98f, 1.00f);
    static readonly Color AccentRed    = new Color(0.76f, 0.22f, 0.24f, 1.00f);
    static readonly Color TextPrimary  = new Color(0.95f, 0.97f, 0.99f, 1.00f);
    static readonly Color TextLabel    = new Color(0.68f, 0.72f, 0.80f, 1.00f);
    static readonly Color TextMuted    = new Color(0.58f, 0.62f, 0.71f, 1.00f);
    static readonly Color TextPlacehld = new Color(0.47f, 0.52f, 0.61f, 1.00f);
    static readonly Color ShadowColor  = new Color(0.00f, 0.00f, 0.00f, 0.55f);

    static TMP_FontAsset Font
    {
        get
        {
            TMP_FontAsset f = TMP_Settings.defaultFontAsset;
            if (f != null) return f;
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            throw new System.Exception("No TMP_FontAsset found in project.");
        }
    }

    public static int All()
    {
        // Rebuild cleanly if already created previously
        GameObject existingCanvas = GameObject.Find("AIChatTest_Canvas");
        if (existingCanvas != null)
        {
            Object.DestroyImmediate(existingCanvas);
        }

        EnsureEventSystem();

        // 1. Separate Canvas so the user's existing API-key Canvas stays untouched
        GameObject canvasGO = NewGO("AIChatTest_Canvas", null);
        UnityEngine.Canvas canvas = canvasGO.AddComponent<UnityEngine.Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        UnityEngine.UI.CanvasScaler scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode         = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode     = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // 2. Always-active Root (listens for E key even while panelRoot is hidden)
        GameObject rootGO = NewGO("AIChatTest_Root", canvasGO.transform);
        StretchFill(RT(rootGO));
        AIChatTestPanelController controller = rootGO.AddComponent<AIChatTestPanelController>();

        // 3. Toggled window container (starts inactive via Awake / Scene)
        GameObject windowGO = NewGO("AIChatTest_Window", rootGO.transform);
        StretchFill(RT(windowGO));

        // Dimmed backdrop
        GameObject backdropGO = NewGO("Backdrop", windowGO.transform);
        StretchFill(RT(backdropGO));
        UnityEngine.UI.Image backdropImg = backdropGO.AddComponent<UnityEngine.UI.Image>();
        backdropImg.color         = BgBackdrop;
        backdropImg.raycastTarget = true;

        // Centered Panel Frame
        GameObject frameGO = NewGO("PanelFrame", windowGO.transform);
        RectTransform frameRT = RT(frameGO);
        frameRT.anchorMin        = new Vector2(0.5f, 0.5f);
        frameRT.anchorMax        = new Vector2(0.5f, 0.5f);
        frameRT.pivot            = new Vector2(0.5f, 0.5f);
        frameRT.anchoredPosition = Vector2.zero;
        frameRT.sizeDelta        = new Vector2(780f, 650f);

        UnityEngine.UI.Image frameImg = frameGO.AddComponent<UnityEngine.UI.Image>();
        frameImg.color         = BgPanel;
        frameImg.raycastTarget = true;

        UnityEngine.UI.Outline frameOutline = frameGO.AddComponent<UnityEngine.UI.Outline>();
        frameOutline.effectColor    = BorderColor;
        frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

        UnityEngine.UI.Shadow frameShadow = frameGO.AddComponent<UnityEngine.UI.Shadow>();
        frameShadow.effectColor    = ShadowColor;
        frameShadow.effectDistance = new Vector2(0f, -8f);

        UnityEngine.UI.VerticalLayoutGroup frameLayout = frameGO.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        frameLayout.padding                = new RectOffset(28, 28, 22, 22);
        frameLayout.spacing                = 12f;
        frameLayout.childAlignment         = TextAnchor.UpperLeft;
        frameLayout.childControlWidth      = true;
        frameLayout.childControlHeight     = true;
        frameLayout.childForceExpandWidth  = true;
        frameLayout.childForceExpandHeight = false;

        // ── Header Row ──────────────────────────────────────────────────────────
        GameObject headerGO = NewGO("HeaderRow", frameGO.transform);
        UnityEngine.UI.HorizontalLayoutGroup headerLayout = headerGO.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerLayout.spacing                = 12f;
        headerLayout.childAlignment         = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth      = true;
        headerLayout.childControlHeight     = true;
        headerLayout.childForceExpandWidth  = false;
        headerLayout.childForceExpandHeight = false;
        AddLayoutElement(headerGO, preferredHeight: 40f);

        TextMeshProUGUI titleTMP = CreateLabel("Title", headerGO.transform, "AI Connection Tester",
            24f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Left, wrap: false);
        AddLayoutElement(titleTMP.gameObject, flexibleWidth: 1f, preferredHeight: 36f);

        TextMeshProUGUI badgeTMP = CreateLabel("ProviderBadge", headerGO.transform, "Not Configured",
            14f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Right, wrap: false);
        AddLayoutElement(badgeTMP.gameObject, preferredWidth: 220f, preferredHeight: 32f);

        UnityEngine.UI.Button closeBtn = CreateButton("CloseButton", headerGO.transform, "Close",
            AccentRed, Color.white, 15f);
        AddLayoutElement(closeBtn.gameObject, preferredWidth: 78f, preferredHeight: 36f);

        // ── Separator ───────────────────────────────────────────────────────────
        GameObject sepGO = NewGO("Separator", frameGO.transform);
        UnityEngine.UI.Image sepImg = sepGO.AddComponent<UnityEngine.UI.Image>();
        sepImg.color         = SepColor;
        sepImg.raycastTarget = false;
        AddLayoutElement(sepGO, minHeight: 1f, preferredHeight: 1f);

        // ── Status / Error Section ──────────────────────────────────────────────
        TextMeshProUGUI statusLabel = CreateLabel("StatusSectionLabel", frameGO.transform, "CONNECTION STATUS / ERRORS",
            14f, FontStyles.Bold, TextLabel, TextAlignmentOptions.Left, wrap: false);
        AddLayoutElement(statusLabel.gameObject, preferredHeight: 20f);

        GameObject statusBoxGO = NewGO("StatusBox", frameGO.transform);
        UnityEngine.UI.Image statusBoxImg = statusBoxGO.AddComponent<UnityEngine.UI.Image>();
        statusBoxImg.color         = BgWell;
        statusBoxImg.raycastTarget = false;
        UnityEngine.UI.Outline statusOutline = statusBoxGO.AddComponent<UnityEngine.UI.Outline>();
        statusOutline.effectColor    = BorderColor;
        statusOutline.effectDistance = new Vector2(1f, -1f);

        UnityEngine.UI.VerticalLayoutGroup statusBoxLayout = statusBoxGO.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        statusBoxLayout.padding                = new RectOffset(14, 14, 10, 10);
        statusBoxLayout.childAlignment         = TextAnchor.UpperLeft;
        statusBoxLayout.childControlWidth      = true;
        statusBoxLayout.childControlHeight     = true;
        statusBoxLayout.childForceExpandWidth  = true;
        statusBoxLayout.childForceExpandHeight = true;
        AddLayoutElement(statusBoxGO, minHeight: 68f, preferredHeight: 76f);

        TextMeshProUGUI statusTMP = CreateLabel("StatusText", statusBoxGO.transform,
            "Ready — Press Tab to configure API key.",
            15f, FontStyles.Normal, TextMuted, TextAlignmentOptions.TopLeft, wrap: true);

        // ── Response Section (Scrollable Text Output) ───────────────────────────
        TextMeshProUGUI respLabel = CreateLabel("ResponseSectionLabel", frameGO.transform, "AI RESPONSE",
            14f, FontStyles.Bold, TextLabel, TextAlignmentOptions.Left, wrap: false);
        AddLayoutElement(respLabel.gameObject, preferredHeight: 20f);

        GameObject scrollGO = NewGO("ResponseScrollView", frameGO.transform);
        UnityEngine.UI.Image scrollBg = scrollGO.AddComponent<UnityEngine.UI.Image>();
        scrollBg.color         = BgWell;
        scrollBg.raycastTarget = false;
        UnityEngine.UI.Outline scrollOutline = scrollGO.AddComponent<UnityEngine.UI.Outline>();
        scrollOutline.effectColor    = BorderColor;
        scrollOutline.effectDistance = new Vector2(1f, -1f);
        AddLayoutElement(scrollGO, minHeight: 200f, flexibleHeight: 1f);

        UnityEngine.UI.ScrollRect scrollRect = scrollGO.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal        = false;
        scrollRect.vertical          = true;
        scrollRect.movementType      = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;

        // Viewport (must have Image with raycastTarget = true + RectMask2D)
        GameObject viewportGO = NewGO("Viewport", scrollGO.transform);
        RectTransform viewportRT = RT(viewportGO);
        viewportRT.anchorMin = Vector2.zero;
        viewportRT.anchorMax = Vector2.one;
        viewportRT.offsetMin = new Vector2(14f, 12f);
        viewportRT.offsetMax = new Vector2(-14f, -12f);
        UnityEngine.UI.Image vpImg = viewportGO.AddComponent<UnityEngine.UI.Image>();
        vpImg.color         = new Color(0f, 0f, 0f, 0f);
        vpImg.raycastTarget = true;
        viewportGO.AddComponent<UnityEngine.UI.RectMask2D>();
        scrollRect.viewport = viewportRT;

        // Content (top-stretched + VerticalLayoutGroup + ContentSizeFitter)
        GameObject contentGO = NewGO("Content", viewportGO.transform);
        RectTransform contentRT = RT(contentGO);
        contentRT.anchorMin        = new Vector2(0f, 1f);
        contentRT.anchorMax        = new Vector2(1f, 1f);
        contentRT.pivot            = new Vector2(0.5f, 1f);
        contentRT.anchoredPosition = Vector2.zero;
        contentRT.sizeDelta        = Vector2.zero;

        UnityEngine.UI.VerticalLayoutGroup contentLayout = contentGO.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        contentLayout.childAlignment         = TextAnchor.UpperLeft;
        contentLayout.childControlWidth      = true;
        contentLayout.childControlHeight     = true;
        contentLayout.childForceExpandWidth  = true;
        contentLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter contentFitter = contentGO.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        contentFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit   = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        scrollRect.content = contentRT;

        TextMeshProUGUI responseTMP = CreateLabel("ResponseText", contentGO.transform,
            "Write a message below and press Send to see the AI response here.",
            16f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.TopLeft, wrap: true);

        // ── Message Input Row ───────────────────────────────────────────────────
        TextMeshProUGUI msgLabel = CreateLabel("MessageSectionLabel", frameGO.transform, "YOUR MESSAGE",
            14f, FontStyles.Bold, TextLabel, TextAlignmentOptions.Left, wrap: false);
        AddLayoutElement(msgLabel.gameObject, preferredHeight: 20f);

        GameObject inputRowGO = NewGO("InputRow", frameGO.transform);
        UnityEngine.UI.HorizontalLayoutGroup inputRowLayout = inputRowGO.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        inputRowLayout.spacing                = 12f;
        inputRowLayout.childAlignment         = TextAnchor.MiddleLeft;
        inputRowLayout.childControlWidth      = true;
        inputRowLayout.childControlHeight     = true;
        inputRowLayout.childForceExpandWidth  = false;
        inputRowLayout.childForceExpandHeight = true;
        AddLayoutElement(inputRowGO, minHeight: 76f, preferredHeight: 84f);

        TMP_InputField msgInput = CreateInputField("MessageInput", inputRowGO.transform,
            "Type your message to the AI... (Enter or Send)");
        AddLayoutElement(msgInput.gameObject, flexibleWidth: 1f);

        UnityEngine.UI.Button sendBtn = CreateButton("SendButton", inputRowGO.transform, "Send",
            AccentBlue, Color.white, 17f);
        AddLayoutElement(sendBtn.gameObject, preferredWidth: 136f);

        // ── Footer Hint ─────────────────────────────────────────────────────────
        TextMeshProUGUI hintTMP = CreateLabel("HintText", frameGO.transform,
            "Press E to open/close this menu  |  Press Tab for API Key Setup",
            14f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, wrap: false);
        AddLayoutElement(hintTMP.gameObject, preferredHeight: 24f);

        // Start hidden until E is pressed
        windowGO.SetActive(false);

        // Wire controller serialized fields
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("panelRoot").objectReferenceValue          = windowGO;
        so.FindProperty("inputMessage").objectReferenceValue       = msgInput;
        so.FindProperty("btnSend").objectReferenceValue            = sendBtn;
        so.FindProperty("btnClose").objectReferenceValue           = closeBtn;
        so.FindProperty("textResponse").objectReferenceValue       = responseTMP;
        so.FindProperty("textStatus").objectReferenceValue         = statusTMP;
        so.FindProperty("textProviderBadge").objectReferenceValue  = badgeTMP;
        so.FindProperty("responseScrollRect").objectReferenceValue = scrollRect;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[BuildAIChatTestPanel] Built and saved AIChatTest_Canvas cleanly.");
        return 0;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        GameObject esGO = NewGO("EventSystem", null);
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<InputSystemUIInputModule>();
    }

    static TextMeshProUGUI CreateLabel(string name, Transform parent, string text,
        float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment, bool wrap)
    {
        GameObject go = NewGO(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font             = Font;
        tmp.text             = text;
        tmp.fontSize         = fontSize;
        tmp.fontStyle        = style;
        tmp.color            = color;
        tmp.alignment        = alignment;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.raycastTarget    = false;
        return tmp;
    }

    static UnityEngine.UI.Button CreateButton(string name, Transform parent, string text,
        Color bgColor, Color fgColor, float fontSize)
    {
        GameObject go = NewGO(name, parent);
        UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
        img.color         = bgColor;
        img.raycastTarget = true;

        UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = img;

        UnityEngine.UI.ColorBlock cb = btn.colors;
        cb.normalColor      = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor     = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.selectedColor    = cb.highlightedColor;
        cb.disabledColor    = new Color(0.55f, 0.55f, 0.55f, 0.65f);
        cb.colorMultiplier  = 1f;
        cb.fadeDuration     = 0.12f;
        btn.colors          = cb;

        GameObject labelGO = NewGO("Label", go.transform);
        StretchFill(RT(labelGO));
        TextMeshProUGUI tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.font             = Font;
        tmp.text             = text;
        tmp.fontSize         = fontSize;
        tmp.fontStyle        = FontStyles.Bold;
        tmp.color            = fgColor;
        tmp.alignment        = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget    = false;

        return btn;
    }

    static TMP_InputField CreateInputField(string name, Transform parent, string placeholderText)
    {
        GameObject go = NewGO(name, parent);
        UnityEngine.UI.Image bg = go.AddComponent<UnityEngine.UI.Image>();
        bg.color         = BgInput;
        bg.raycastTarget = true;

        UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor    = InputBorder;
        outline.effectDistance = new Vector2(1f, -1f);

        TMP_InputField field = go.AddComponent<TMP_InputField>();
        field.targetGraphic = bg;
        field.lineType      = TMP_InputField.LineType.MultiLineSubmit;

        GameObject areaGO = NewGO("Text Area", go.transform);
        RectTransform areaRT = RT(areaGO);
        areaRT.anchorMin = Vector2.zero;
        areaRT.anchorMax = Vector2.one;
        areaRT.offsetMin = new Vector2(12f, 10f);
        areaRT.offsetMax = new Vector2(-12f, -10f);
        areaGO.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject phGO = NewGO("Placeholder", areaGO.transform);
        StretchFill(RT(phGO));
        TextMeshProUGUI phTMP = phGO.AddComponent<TextMeshProUGUI>();
        phTMP.font             = Font;
        phTMP.text             = placeholderText;
        phTMP.fontSize         = 16f;
        phTMP.fontStyle        = FontStyles.Italic;
        phTMP.color            = TextPlacehld;
        phTMP.alignment        = TextAlignmentOptions.TopLeft;
        phTMP.textWrappingMode = TextWrappingModes.Normal;
        phTMP.raycastTarget    = false;

        GameObject txtGO = NewGO("Text", areaGO.transform);
        StretchFill(RT(txtGO));
        TextMeshProUGUI txtTMP = txtGO.AddComponent<TextMeshProUGUI>();
        txtTMP.font             = Font;
        txtTMP.text             = "";
        txtTMP.fontSize         = 16f;
        txtTMP.color            = TextPrimary;
        txtTMP.alignment        = TextAlignmentOptions.TopLeft;
        txtTMP.textWrappingMode = TextWrappingModes.Normal;
        txtTMP.raycastTarget    = false;

        SerializedObject so = new SerializedObject(field);
        so.FindProperty("m_TextViewport").objectReferenceValue  = areaRT;
        so.FindProperty("m_TextComponent").objectReferenceValue = txtTMP;
        so.FindProperty("m_Placeholder").objectReferenceValue   = phTMP;
        so.ApplyModifiedProperties();

        return field;
    }

    static UnityEngine.UI.LayoutElement AddLayoutElement(GameObject go,
        float minWidth = -1f, float minHeight = -1f,
        float preferredWidth = -1f, float preferredHeight = -1f,
        float flexibleWidth = -1f, float flexibleHeight = -1f)
    {
        UnityEngine.UI.LayoutElement le = go.AddComponent<UnityEngine.UI.LayoutElement>();
        if (minWidth >= 0f)        le.minWidth        = minWidth;
        if (minHeight >= 0f)       le.minHeight       = minHeight;
        if (preferredWidth >= 0f)  le.preferredWidth  = preferredWidth;
        if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
        if (flexibleWidth >= 0f)   le.flexibleWidth   = flexibleWidth;
        if (flexibleHeight >= 0f)  le.flexibleHeight  = flexibleHeight;
        return le;
    }

    static void StretchFill(RectTransform rt)
    {
        rt.anchorMin        = Vector2.zero;
        rt.anchorMax        = Vector2.one;
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta        = Vector2.zero;
    }

    static RectTransform RT(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        return rt != null ? rt : go.AddComponent<RectTransform>();
    }

    static GameObject NewGO(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }
}
