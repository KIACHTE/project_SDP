using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu: Play (new save), Continue (pick or delete a save), Settings, Quit.
/// Fades in from black on start and fades picture + sound out before loading the game.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject continuePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Main Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Continue Panel")]
    [SerializeField] private Transform saveListContent;
    [SerializeField] private Button saveRowTemplate;
    [SerializeField] private GameObject noSavesText;
    [SerializeField] private Button continueBackButton;
    [Tooltip("Seconds the DELETE button waits for the confirming second click.")]
    [SerializeField] private float deleteConfirmWindow = 3f;

    [Header("Settings Panel")]
    [SerializeField] private Button settingsBackButton;

    [Header("Fade")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private float fadeInTime = 2.5f;
    [SerializeField] private float fadeOutTime = 1.6f;

    [Header("Audio")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip clickClip;

    private readonly List<GameObject> rows = new List<GameObject>();
    private bool leaving;

    // vertex colours; the button's colour tint multiplies on top of these
    private static readonly Color DeleteColor = new Color(0.78f, 0.75f, 0.7f, 1f);
    private static readonly Color DeleteArmedColor = new Color(1f, 0.42f, 0.34f, 1f);
    private TMP_Text armedDelete;
    private float armedUntil;

    private void Awake()
    {
        playButton.onClick.AddListener(() => { Click(); StartGame(SaveSystem.CreateNew(gameSceneName)); });
        continueButton.onClick.AddListener(() => { Click(); ShowPanel(continuePanel); RebuildSaveList(); });
        settingsButton.onClick.AddListener(() => { Click(); ShowPanel(settingsPanel); });
        quitButton.onClick.AddListener(() => { Click(); Quit(); });
        continueBackButton.onClick.AddListener(() => { Click(); ShowPanel(mainPanel); });
        settingsBackButton.onClick.AddListener(() => { Click(); ShowPanel(mainPanel); });
        saveRowTemplate.gameObject.SetActive(false);
    }

    private void Start()
    {
        AudioListener.volume = GameSettings.MasterVolume;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowPanel(mainPanel);
        continueButton.interactable = SaveSystem.HasSaves();
        if (fade != null) StartCoroutine(Fade(1f, 0f, fadeInTime, false));
    }

    private void Update()
    {
        if (armedDelete != null && Time.unscaledTime > armedUntil) DisarmDelete();
        if (leaving || Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame && !mainPanel.activeSelf)
        {
            Click();
            ShowPanel(mainPanel);
        }
    }

    private void ShowPanel(GameObject panel)
    {
        DisarmDelete();
        mainPanel.SetActive(panel == mainPanel);
        continuePanel.SetActive(panel == continuePanel);
        settingsPanel.SetActive(panel == settingsPanel);
    }

    private void RebuildSaveList()
    {
        armedDelete = null;
        foreach (GameObject r in rows) Destroy(r);
        rows.Clear();

        List<SaveData> saves = SaveSystem.ListSaves();
        noSavesText.SetActive(saves.Count == 0);
        foreach (SaveData save in saves)
        {
            Button row = Instantiate(saveRowTemplate, saveListContent);
            row.gameObject.SetActive(true);
            row.GetComponentInChildren<TMP_Text>().text =
                $"CASE {save.caseNumber:00}      {save.LastPlayedLocal.ToString("dd MMM yyyy  HH:mm", CultureInfo.InvariantCulture)}      {FormatPlayTime(save.playTimeSeconds)}";
            SaveData captured = save;
            row.onClick.AddListener(() => { Click(); StartGame(captured); });
            AddDeleteButton(row, captured);
            rows.Add(row.gameObject);
        }
    }

    /// <summary>A small DELETE text button at the right end of a save row. First click arms it, second click deletes.</summary>
    private void AddDeleteButton(Button row, SaveData save)
    {
        Button del = Instantiate(continueBackButton, row.transform);
        del.name = "DeleteButton";
        del.onClick.RemoveAllListeners();

        var rt = (RectTransform)del.transform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-10f, 0f);
        rt.sizeDelta = new Vector2(230f, 0f);

        TMP_Text label = del.GetComponent<TMP_Text>();
        label.text = "DELETE";
        label.fontSize = 18f;
        label.characterSpacing = 6f;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.color = DeleteColor;

        ColorBlock colors = del.colors;
        colors.highlightedColor = new Color(1f, 0.55f, 0.45f, 1f);
        colors.selectedColor = colors.normalColor;
        del.colors = colors;

        del.onClick.AddListener(() =>
        {
            Click();
            if (armedDelete == label)
            {
                armedDelete = null;
                SaveSystem.Delete(save);
                RebuildSaveList();
                continueButton.interactable = SaveSystem.HasSaves();
                return;
            }
            DisarmDelete();
            armedDelete = label;
            armedUntil = Time.unscaledTime + deleteConfirmWindow;
            label.text = "CONFIRM DELETE?";
            label.color = DeleteArmedColor;
        });
    }

    private void DisarmDelete()
    {
        if (armedDelete != null)
        {
            armedDelete.text = "DELETE";
            armedDelete.color = DeleteColor;
        }
        armedDelete = null;
    }

    private static string FormatPlayTime(float seconds)
    {
        TimeSpan t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m" : $"{Mathf.Max(0, t.Minutes)} min";
    }

    private void StartGame(SaveData save)
    {
        if (leaving) return;
        leaving = true;
        SaveSystem.SetCurrent(save);
        string scene = string.IsNullOrEmpty(save.sceneName) ? gameSceneName : save.sceneName;
        StartCoroutine(LeaveAndLoad(scene));
    }

    private IEnumerator LeaveAndLoad(string scene)
    {
        yield return Fade(0f, 1f, fadeOutTime, true);
        SceneManager.LoadScene(scene);
    }

    private IEnumerator Fade(float from, float to, float duration, bool fadeAudio)
    {
        fade.gameObject.SetActive(true);
        fade.blocksRaycasts = true;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            fade.alpha = Mathf.Lerp(from, to, k);
            if (fadeAudio) AudioListener.volume = GameSettings.MasterVolume * (1f - k);
            yield return null;
        }
        fade.alpha = to;
        fade.blocksRaycasts = to > 0.5f;
        if (to <= 0f) fade.gameObject.SetActive(false);
    }

    private void Click()
    {
        if (uiAudio != null && clickClip != null) uiAudio.PlayOneShot(clickClip);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
