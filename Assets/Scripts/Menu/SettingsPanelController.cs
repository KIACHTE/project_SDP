using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds a simple settings page at runtime, in the menu's text-button style:
///   LABEL            &lt;  VALUE  &gt;
/// Graphics (display mode, resolution, quality, vsync), Sound (master volume) and
/// Controls (mouse sensitivity, invert Y). Every change is saved and applied right away
/// through <see cref="GameSettings"/>.
/// </summary>
public class SettingsPanelController : MonoBehaviour
{
    [Header("Style templates (cloned, never changed)")]
    [Tooltip("A TMP text button to copy the look from (for example the panel's BACK button).")]
    [SerializeField] private Button buttonTemplate;
    [Tooltip("A TMP text to copy the section-heading look from (for example the panel's header).")]
    [SerializeField] private TMP_Text headingTemplate;

    [Header("Layout (anchored to the panel's left middle)")]
    [SerializeField] private float left = 150f;
    [SerializeField] private float top = 55f;
    [SerializeField] private float lineHeight = 40f;
    [SerializeField] private float valueColumn = 380f;
    [SerializeField] private float valueWidth = 240f;
    [SerializeField] private float fontSize = 22f;

    [Header("Audio")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip clickClip;

    private static readonly Color LabelColor = new Color(0.74f, 0.71f, 0.65f, 1f);

    private readonly List<Action> refreshers = new List<Action>();
    private List<Vector2Int> resolutions;
    private float y;
    private bool built;

    private void OnEnable()
    {
        if (!built) Build();
        foreach (Action r in refreshers) r();
    }

    private void Build()
    {
        built = true;
        GameSettings.Load();
        resolutions = GameSettings.AvailableResolutions();
        y = top;

        Heading("GRAPHICS");
        Row("DISPLAY MODE",
            () => GameSettings.Fullscreen ? "FULLSCREEN" : "WINDOWED",
            d => GameSettings.SetDisplay(!GameSettings.Fullscreen, GameSettings.ResolutionWidth, GameSettings.ResolutionHeight));
        Row("RESOLUTION",
            () => GameSettings.ResolutionWidth + " x " + GameSettings.ResolutionHeight,
            d =>
            {
                int i = ResolutionIndex();
                i = (i + d + resolutions.Count) % resolutions.Count;
                GameSettings.SetDisplay(GameSettings.Fullscreen, resolutions[i].x, resolutions[i].y);
            });
        Row("QUALITY",
            () => GameSettings.QualityNames[GameSettings.Quality],
            d => GameSettings.SetQuality((GameSettings.Quality + d + GameSettings.QualityNames.Length) % GameSettings.QualityNames.Length));
        Row("VSYNC",
            () => GameSettings.VSync ? "ON" : "OFF",
            d => GameSettings.SetVSync(!GameSettings.VSync));

        Heading("SOUND");
        Row("MASTER VOLUME",
            () => Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%",
            d => GameSettings.SetMasterVolume(Mathf.Round(GameSettings.MasterVolume * 10f + d) / 10f));

        Heading("CONTROLS");
        Row("MOUSE SENSITIVITY",
            () => GameSettings.MouseSensitivity.ToString("0.0", CultureInfo.InvariantCulture) + "x",
            d => GameSettings.SetMouseSensitivity(Mathf.Round(GameSettings.MouseSensitivity * 10f + d) / 10f));
        Row("INVERT Y",
            () => GameSettings.InvertY ? "ON" : "OFF",
            d => GameSettings.SetInvertY(!GameSettings.InvertY));
    }

    private int ResolutionIndex()
    {
        for (int i = 0; i < resolutions.Count; i++)
            if (resolutions[i].x == GameSettings.ResolutionWidth && resolutions[i].y == GameSettings.ResolutionHeight) return i;
        return resolutions.Count - 1;
    }

    // ---------- UI building ----------

    private void Heading(string text)
    {
        if (y < top) y -= lineHeight * 0.35f; // a little air above every section but the first
        TMP_Text h = Instantiate(headingTemplate, transform);
        h.name = "Heading_" + text;
        h.text = text;
        h.fontSize = fontSize * 0.8f;
        Place(h.rectTransform, left, 400f);
        y -= lineHeight;
    }

    /// <param name="value">Text shown for the current value.</param>
    /// <param name="step">Called with -1 (previous) or +1 (next).</param>
    private void Row(string label, Func<string> value, Action<int> step)
    {
        TMP_Text l = Instantiate(headingTemplate, transform);
        l.name = "Label_" + label;
        l.text = label;
        l.fontSize = fontSize;
        l.characterSpacing = 4f;
        l.color = LabelColor;
        Place(l.rectTransform, left + 24f, valueColumn - 24f);

        Button prev = MakeButton("<", left + valueColumn, 36f, TextAlignmentOptions.Midline);
        Button val = MakeButton("", left + valueColumn + 36f, valueWidth, TextAlignmentOptions.Midline);
        Button next = MakeButton(">", left + valueColumn + 36f + valueWidth, 36f, TextAlignmentOptions.Midline);
        TMP_Text valText = val.GetComponent<TMP_Text>();

        Action refresh = () => valText.text = value();
        refreshers.Add(refresh);
        prev.onClick.AddListener(() => { Click(); step(-1); refresh(); });
        val.onClick.AddListener(() => { Click(); step(+1); refresh(); });
        next.onClick.AddListener(() => { Click(); step(+1); refresh(); });
        refresh();

        y -= lineHeight;
    }

    private Button MakeButton(string text, float x, float width, TextAlignmentOptions align)
    {
        Button b = Instantiate(buttonTemplate, transform);
        b.onClick.RemoveAllListeners();
        b.name = "Btn_" + (text.Length > 0 ? text : "Value");
        TMP_Text t = b.GetComponent<TMP_Text>();
        t.text = text;
        t.fontSize = fontSize;
        t.characterSpacing = 4f;
        t.alignment = align;
        Place(b.GetComponent<RectTransform>(), x, width);
        return b;
    }

    private void Place(RectTransform rt, float x, float width)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, lineHeight);
        rt.gameObject.SetActive(true);
    }

    private void Click()
    {
        if (uiAudio != null && clickClip != null) uiAudio.PlayOneShot(clickClip);
    }
}
