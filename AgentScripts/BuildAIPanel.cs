// AgentScripts/BuildAIPanel.cs
// Run via: unity command script run --file AgentScripts/BuildAIPanel.cs --entry BuildAIPanel.All
// Lives OUTSIDE Assets/ so it does NOT trigger a domain reload when edited.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

public static class BuildAIPanel
{
    // Panel dimensions
    const float PW = 500f;
    const float PH = 440f;

    // Colour palette
    static readonly Color BgPanel     = new Color(0.09f, 0.09f, 0.12f, 0.95f);
    static readonly Color BgInput     = new Color(0.17f, 0.17f, 0.22f, 1.00f);
    static readonly Color BgDropdown  = new Color(0.14f, 0.14f, 0.19f, 1.00f);
    static readonly Color BgDropItem  = new Color(0.20f, 0.20f, 0.27f, 1.00f);
    static readonly Color AccentBlue  = new Color(0.18f, 0.56f, 0.95f, 1.00f);
    static readonly Color AccentRed   = new Color(0.82f, 0.22f, 0.22f, 1.00f);
    static readonly Color White       = Color.white;
    static readonly Color LabelGray   = new Color(0.72f, 0.72f, 0.78f, 1.00f);
    static readonly Color StatusGray  = new Color(0.58f, 0.58f, 0.65f, 1.00f);
    static readonly Color PHColor     = new Color(0.42f, 0.42f, 0.48f, 1.00f);
    static readonly Color SepColor    = new Color(1.00f, 1.00f, 1.00f, 0.08f);
    static readonly Color Transparent = new Color(0, 0, 0, 0);

    static TMP_FontAsset GetFont()
    {
        // 1. Try TMP Settings safely (may throw if TMP Essential Resources not imported)
        try
        {
            var f = TMP_Settings.defaultFontAsset;
            if (f != null) return f;
        }
        catch { /* TMP Essential Resources not yet imported — fall through */ }

        // 2. Search AssetDatabase for any imported TMP_FontAsset
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

        // 3. Load from the ugui package bundled font (always present in Unity 6)
        var bundled = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Packages/com.unity.ugui/Runtime/TMP/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (bundled != null) return bundled;

        // 4. Load from TextMeshPro package (older Unity layout)
        var legacy = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Packages/com.unity.textmeshpro/Assets/TextMeshPro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (legacy != null) return legacy;

        // 5. Last resort: find any .asset with SDF in name under Packages
        foreach (string g in AssetDatabase.FindAssets("LiberationSans SDF"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset != null) return asset;
        }

        throw new System.Exception(
            "[BuildAIPanel] No TMP_FontAsset found. Open Window > TextMeshPro > Import TMP Essential Resources first.");
    }
    static TMP_FontAsset Font => GetFont();

    // -------------------------------------------------------------------------
    // Entry point
    // -------------------------------------------------------------------------
    public static int All()
    {
        CleanOld();

        Canvas canvas = BuildCanvas();
        EnsureEventSystem();

        // --- Root (always active) ― Tab detection lives here ---
        GameObject root = NewGO("AIPanel_Root", canvas.transform);
        StretchFill(RT(root));
        AISetupPanelController ctrl = root.AddComponent<AISetupPanelController>();

        // --- Panel window (starts hidden) ---
        GameObject win = NewGO("AIPanel_Window", root.transform);
        RectTransform winRT = RT(win);
        winRT.anchorMin = winRT.anchorMax = winRT.pivot = new Vector2(0.5f, 0.5f);
        winRT.anchoredPosition = Vector2.zero;
        winRT.sizeDelta = new Vector2(PW, PH);
        win.AddComponent<Image>().color = BgPanel;

        // Build UI elements (all y-positions expressed as distance from panel TOP)
        // ── Title ──────────────────────────────────────────────────────────────
        TextMeshProUGUI title = Label("Title", win, "AI Provider Setup", 20f,
            FontStyles.Bold, White, TextAlignmentOptions.Center);
        Place(title.gameObject, 0f, 30f, PW - 60f, 32f);

        // ── Close button ───────────────────────────────────────────────────────
        Button closeBtn = Btn("CloseButton", win, "\u2715", AccentRed, White, 15f, FontStyles.Bold);
        Place(closeBtn.gameObject, PW / 2f - 25f, 25f, 36f, 36f);

        // ── Separator ──────────────────────────────────────────────────────────
        GameObject sep = NewGO("Separator", win.transform);
        sep.AddComponent<Image>().color = SepColor;
        Place(sep, 0f, 60f, PW - 20f, 1f);

        // ── Provider row ───────────────────────────────────────────────────────
        TextMeshProUGUI provLbl = Label("ProviderLabel", win, "Provider", 12f,
            FontStyles.Normal, LabelGray, TextAlignmentOptions.Left);
        Place(provLbl.gameObject, 0f, 86f, PW - 40f, 20f);

        TMP_Dropdown dropdown = Dropdown("ProviderDropdown", win);
        Place(dropdown.gameObject, 0f, 118f, PW - 40f, 36f);

        // ── API Key row ────────────────────────────────────────────────────────
        TextMeshProUGUI apiLbl = Label("ApiKeyLabel", win, "API Key", 12f,
            FontStyles.Normal, LabelGray, TextAlignmentOptions.Left);
        Place(apiLbl.gameObject, 0f, 174f, PW - 40f, 20f);

        TMP_InputField apiInput = InputField("ApiKeyInput", win, "Paste your API key here...", true);
        Place(apiInput.gameObject, 0f, 206f, PW - 40f, 36f);

        // ── Model override row ─────────────────────────────────────────────────
        TextMeshProUGUI mdlLbl = Label("ModelLabel", win, "Model override (optional)", 12f,
            FontStyles.Normal, LabelGray, TextAlignmentOptions.Left);
        Place(mdlLbl.gameObject, 0f, 262f, PW - 40f, 20f);

        TMP_InputField mdlInput = InputField("ModelInput", win, "Leave blank for default model...", false);
        Place(mdlInput.gameObject, 0f, 294f, PW - 40f, 36f);

        // ── Hint text ─────────────────────────────────────────────────────────
        TextMeshProUGUI hint = Label("HintText", win,
            "Press Tab to close  \u2502  Supports Groq \u00b7 Gemini \u00b7 OpenAI",
            10f, FontStyles.Italic, SepColor, TextAlignmentOptions.Center);
        hint.enableWordWrapping = false;
        Place(hint.gameObject, 0f, 338f, PW - 40f, 18f);

        // ── Test button ────────────────────────────────────────────────────────
        Button testBtn = Btn("TestButton", win, "Test Connection", AccentBlue, White, 14f, FontStyles.Bold);
        Place(testBtn.gameObject, 0f, 376f, 220f, 44f);

        // ── Status text ────────────────────────────────────────────────────────
        TextMeshProUGUI status = Label("StatusText", win, "", 12f,
            FontStyles.Italic, StatusGray, TextAlignmentOptions.Center);
        status.enableWordWrapping = true;
        Place(status.gameObject, 0f, 424f, PW - 40f, 36f);

        // --- Start hidden ---
        win.SetActive(false);

        // --- Wire AISetupPanelController ---
        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("panelRoot").objectReferenceValue         = win;
        so.FindProperty("dropdownProvider").objectReferenceValue  = dropdown;
        so.FindProperty("inputApiKey").objectReferenceValue       = apiInput;
        so.FindProperty("inputCustomModel").objectReferenceValue  = mdlInput;
        so.FindProperty("btnTestConnection").objectReferenceValue = testBtn;
        so.FindProperty("btnClose").objectReferenceValue          = closeBtn;
        so.FindProperty("textStatus").objectReferenceValue        = status;
        so.ApplyModifiedProperties();

        // --- Remove duplicate ProviderLabel created by guard above ---
        // (The guard attempt left one stray label; remove any extra ones.)
        CleanDuplicateLabels(win, "ProviderLabel");

        // --- Persistent AIServiceManager ---
        EnsureAIServiceManager();

        // --- Save ---
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[BuildAIPanel] Done! Press TAB in Play Mode to toggle the AI Setup Panel. " +
                  "Close button (x) also hides it.");
        return 0;
    }

    // -------------------------------------------------------------------------
    // Canvas / EventSystem / AIServiceManager
    // -------------------------------------------------------------------------
    static Canvas BuildCanvas()
    {
        GameObject go = NewGO("AI_Canvas", null);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode  = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 100;

        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight  = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return c;
    }

    static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        GameObject go = NewGO("EventSystem", null);
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();   // New Input System
    }

    static void EnsureAIServiceManager()
    {
        if (UnityEngine.Object.FindFirstObjectByType<AIServiceManager>() != null) return;
        NewGO("AIServiceManager_Root", null).AddComponent<AIServiceManager>();
    }

    static void CleanOld()
    {
        foreach (string n in new[] { "AI_Canvas", "AIServiceManager_Root" })
        {
            GameObject o = GameObject.Find(n);
            if (o != null) UnityEngine.Object.DestroyImmediate(o);
        }
    }

    // -------------------------------------------------------------------------
    // UI element factories
    // -------------------------------------------------------------------------

    static TextMeshProUGUI Label(string name, GameObject parent, string text,
        float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = NewGO(name, parent.transform);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text             = text;
        t.fontSize         = size;
        t.fontStyle        = style;
        t.color            = color;
        t.alignment        = align;
        t.font             = Font;
        t.enableWordWrapping = false;
        return t;
    }

    static Button Btn(string name, GameObject parent, string labelText,
        Color bg, Color fg, float fontSize, FontStyles style)
    {
        GameObject go  = NewGO(name, parent.transform);
        Image img      = go.AddComponent<Image>();
        img.color      = bg;
        Button btn     = go.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb      = btn.colors;
        cb.highlightedColor = Color.Lerp(bg, White, 0.18f);
        cb.pressedColor     = Color.Lerp(bg, Color.black, 0.25f);
        cb.selectedColor    = cb.highlightedColor;
        btn.colors          = cb;

        GameObject lgo = NewGO("Label", go.transform);
        TextMeshProUGUI t = lgo.AddComponent<TextMeshProUGUI>();
        t.text          = labelText;
        t.fontSize      = fontSize;
        t.fontStyle     = style;
        t.color         = fg;
        t.alignment     = TextAlignmentOptions.Center;
        t.font          = Font;
        t.enableWordWrapping = false;
        StretchFill(RT(lgo));
        return btn;
    }

    static TMP_InputField InputField(string name, GameObject parent,
        string placeholder, bool password)
    {
        GameObject go = NewGO(name, parent.transform);
        go.AddComponent<Image>().color = BgInput;
        TMP_InputField field = go.AddComponent<TMP_InputField>();

        // Text Area
        GameObject area = NewGO("Text Area", go.transform);
        area.AddComponent<RectMask2D>();
        RectTransform areaRT = RT(area);
        areaRT.anchorMin      = Vector2.zero;
        areaRT.anchorMax      = Vector2.one;
        areaRT.offsetMin      = new Vector2(10f,  2f);
        areaRT.offsetMax      = new Vector2(-10f, -2f);

        // Placeholder
        GameObject phGO = NewGO("Placeholder", area.transform);
        TextMeshProUGUI phTMP = phGO.AddComponent<TextMeshProUGUI>();
        phTMP.text             = placeholder;
        phTMP.fontSize         = 13f;
        phTMP.color            = PHColor;
        phTMP.fontStyle        = FontStyles.Italic;
        phTMP.alignment        = TextAlignmentOptions.Left;
        phTMP.font             = Font;
        phTMP.enableWordWrapping = false;
        StretchFill(RT(phGO));

        // Input text
        GameObject txtGO = NewGO("Text", area.transform);
        TextMeshProUGUI txtTMP = txtGO.AddComponent<TextMeshProUGUI>();
        txtTMP.text             = "";
        txtTMP.fontSize         = 13f;
        txtTMP.color            = White;
        txtTMP.alignment        = TextAlignmentOptions.Left;
        txtTMP.font             = Font;
        txtTMP.enableWordWrapping = false;
        StretchFill(RT(txtGO));

        // Wire via SerializedObject (avoids touching protected setters)
        SerializedObject so = new SerializedObject(field);
        so.FindProperty("m_TextComponent").objectReferenceValue = txtTMP;
        so.FindProperty("m_Placeholder").objectReferenceValue   = phTMP;
        so.ApplyModifiedProperties();

        if (password)
            field.contentType = TMP_InputField.ContentType.Password;

        return field;
    }

    static TMP_Dropdown Dropdown(string name, GameObject parent)
    {
        GameObject go = NewGO(name, parent.transform);
        go.AddComponent<Image>().color = BgDropdown;
        TMP_Dropdown dd = go.AddComponent<TMP_Dropdown>();

        // Caption label
        GameObject lgo = NewGO("Label", go.transform);
        TextMeshProUGUI caption = lgo.AddComponent<TextMeshProUGUI>();
        caption.text        = "Groq";
        caption.fontSize    = 13f;
        caption.color       = White;
        caption.alignment   = TextAlignmentOptions.Left;
        caption.font        = Font;
        caption.enableWordWrapping = false;
        RectTransform cRT = RT(lgo);
        cRT.anchorMin = Vector2.zero;
        cRT.anchorMax = Vector2.one;
        cRT.offsetMin = new Vector2(10f, 2f);
        cRT.offsetMax = new Vector2(-28f, -2f);

        // Arrow indicator
        GameObject arrowGO = NewGO("Arrow", go.transform);
        Image arrowImg     = arrowGO.AddComponent<Image>();
        arrowImg.color     = LabelGray;
        RectTransform aRT  = RT(arrowGO);
        aRT.anchorMin = aRT.anchorMax = new Vector2(1f, 0.5f);
        aRT.pivot          = new Vector2(1f, 0.5f);
        aRT.anchoredPosition = new Vector2(-8f, 0f);
        aRT.sizeDelta        = new Vector2(14f, 8f);

        // ── Template (hidden at edit-time, shown by TMP_Dropdown at runtime) ──
        GameObject tmpl = NewGO("Template", go.transform);
        tmpl.AddComponent<Image>().color = BgDropdown;
        RectTransform tmplRT = RT(tmpl);
        tmplRT.anchorMin = new Vector2(0f, 0f);
        tmplRT.anchorMax = new Vector2(1f, 0f);
        tmplRT.pivot     = new Vector2(0.5f, 1f);
        tmplRT.anchoredPosition = new Vector2(0f, 2f);
        tmplRT.sizeDelta        = new Vector2(0f, 120f);

        ScrollRect sr    = tmpl.AddComponent<ScrollRect>();
        sr.horizontal    = false;
        sr.movementType  = ScrollRect.MovementType.Clamped;
        tmpl.AddComponent<Canvas>();
        tmpl.AddComponent<CanvasGroup>();

        // Viewport
        GameObject vp    = NewGO("Viewport", tmpl.transform);
        vp.AddComponent<Image>().color = Transparent;
        Mask vpMask      = vp.AddComponent<Mask>();
        vpMask.showMaskGraphic = false;
        RectTransform vpRT = RT(vp);
        vpRT.anchorMin     = Vector2.zero;
        vpRT.anchorMax     = Vector2.one;
        vpRT.pivot         = new Vector2(0f, 1f);
        vpRT.sizeDelta     = new Vector2(-18f, 0f);
        sr.viewport        = vpRT;

        // Content
        GameObject content = NewGO("Content", vp.transform);
        RectTransform contentRT = RT(content);
        contentRT.anchorMin = new Vector2(0f, 1f);
        contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot     = new Vector2(0.5f, 1f);
        contentRT.sizeDelta = new Vector2(0f, 28f);
        sr.content          = contentRT;

        // Item prototype
        GameObject item = NewGO("Item", content.transform);
        RectTransform itemRT = RT(item);
        itemRT.anchorMin = new Vector2(0f, 0.5f);
        itemRT.anchorMax = new Vector2(1f, 0.5f);
        itemRT.sizeDelta = new Vector2(0f, 28f);
        Toggle toggle    = item.AddComponent<Toggle>();

        // Item background
        GameObject bgGO  = NewGO("Item Background", item.transform);
        Image bgImg      = bgGO.AddComponent<Image>();
        bgImg.color      = BgDropItem;
        StretchFill(RT(bgGO));
        toggle.targetGraphic = bgImg;

        // Item checkmark
        GameObject ckGO  = NewGO("Item Checkmark", item.transform);
        Image ckImg      = ckGO.AddComponent<Image>();
        ckImg.color      = AccentBlue;
        RectTransform ckRT = RT(ckGO);
        ckRT.anchorMin   = ckRT.anchorMax = new Vector2(0f, 0.5f);
        ckRT.pivot       = new Vector2(0f, 0.5f);
        ckRT.anchoredPosition = new Vector2(4f, 0f);
        ckRT.sizeDelta   = new Vector2(14f, 14f);
        toggle.graphic   = ckImg;

        // Item label
        GameObject ilGO  = NewGO("Item Label", item.transform);
        TextMeshProUGUI il = ilGO.AddComponent<TextMeshProUGUI>();
        il.text          = "Option";
        il.fontSize      = 13f;
        il.color         = White;
        il.alignment     = TextAlignmentOptions.Left;
        il.font          = Font;
        il.enableWordWrapping = false;
        RectTransform ilRT = RT(ilGO);
        ilRT.anchorMin   = Vector2.zero;
        ilRT.anchorMax   = Vector2.one;
        ilRT.offsetMin   = new Vector2(22f, 0f);
        ilRT.offsetMax   = new Vector2(-4f, 0f);

        tmpl.SetActive(false);

        // Wire internal references
        SerializedObject so = new SerializedObject(dd);
        so.FindProperty("m_CaptionText").objectReferenceValue = caption;
        so.FindProperty("m_ItemText").objectReferenceValue    = il;
        so.FindProperty("m_Template").objectReferenceValue    = tmplRT;
        so.ApplyModifiedProperties();

        // Populate with provider names
        dd.ClearOptions();
        dd.AddOptions(new List<string>(Enum.GetNames(typeof(AIProvider))));
        dd.value = 0;
        dd.RefreshShownValue();

        return dd;
    }

    // -------------------------------------------------------------------------
    // Layout helpers
    // -------------------------------------------------------------------------

    // Place a child inside AIPanel_Window using (distFromTop) so layout reads top-to-bottom.
    static void Place(GameObject go, float cx, float distFromTop, float w, float h)
    {
        RectTransform rt      = RT(go);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition   = new Vector2(cx, PH / 2f - distFromTop);
        rt.sizeDelta          = new Vector2(w, h);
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

    static void CleanDuplicateLabels(GameObject parent, string childName)
    {
        // The guard block above created one extra ProviderLabel; remove it.
        List<Transform> matches = new List<Transform>();
        foreach (Transform t in parent.transform)
            if (t.name == childName) matches.Add(t);
        for (int i = matches.Count - 1; i >= 1; i--)
            UnityEngine.Object.DestroyImmediate(matches[i].gameObject);
    }
}
