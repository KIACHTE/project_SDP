using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// In-game pause menu, opened with Esc (gamepad Start):
///   CONTINUE / SETTINGS / AI CONFIGURATION / QUIT TO MAIN MENU.
/// Freezes game time while open and reports itself to <see cref="UiBlocker"/> so the detective
/// stops reading input and the cursor is freed. Esc always steps back one level:
/// AI test panel → closed, AI setup / settings → pause menu, pause menu → game.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    private enum State { Closed, Main, Settings, AiSetup }

    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Panels")]
    [Tooltip("Everything of the pause menu (dim background + panels). Hidden while playing.")]
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject dim;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button aiSetupButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button settingsBackButton;

    [Header("AI panels")]
    [SerializeField] private AISetupPanelController aiSetupPanel;
    [SerializeField] private AIChatTestPanelController aiChatPanel;

    [Header("Fade (quit to main menu)")]
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private float fadeOutTime = 1.2f;

    [Header("Audio")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip clickClip;

    private State state = State.Closed;
    private bool leaving;

    public bool IsOpen => state != State.Closed;

    private void Awake()
    {
        continueButton.onClick.AddListener(() => { Click(); Close(); });
        settingsButton.onClick.AddListener(() => { Click(); Show(State.Settings); });
        aiSetupButton.onClick.AddListener(() => { Click(); Show(State.AiSetup); });
        quitButton.onClick.AddListener(() => { Click(); QuitToMainMenu(); });
        settingsBackButton.onClick.AddListener(() => { Click(); Show(State.Main); });
        aiSetupButton.interactable = aiSetupPanel != null;

        if (fade != null) fade.gameObject.SetActive(false);
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        UiBlocker.Set(this, false);
    }

    private void Update()
    {
        if (leaving) return;

        // the AI setup panel was closed with its own Close button: come back to the menu
        if (state == State.AiSetup && aiSetupPanel != null && !aiSetupPanel.IsVisible)
            Show(State.Main);

        if (!BackPressed()) return;

        if (aiChatPanel != null && aiChatPanel.IsVisible)
        {
            aiChatPanel.Hide();
            return;
        }

        switch (state)
        {
            case State.Closed: Click(); Show(State.Main); break;
            case State.Main: Click(); Close(); break;
            default: Click(); Show(State.Main); break; // settings / AI setup → back
        }
    }

    private static bool BackPressed()
    {
        return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
    }

    private void Show(State next)
    {
        if (state == State.AiSetup && next != State.AiSetup && aiSetupPanel != null && aiSetupPanel.IsVisible)
            aiSetupPanel.Hide();

        state = next;
        root.SetActive(true);
        mainPanel.SetActive(next == State.Main);
        settingsPanel.SetActive(next == State.Settings);
        if (dim != null) dim.SetActive(true);
        if (next == State.AiSetup && aiSetupPanel != null) aiSetupPanel.Show();

        Time.timeScale = 0f;
        UiBlocker.Set(this, true);
    }

    private void Close()
    {
        if (aiSetupPanel != null && aiSetupPanel.IsVisible) aiSetupPanel.Hide();
        state = State.Closed;
        root.SetActive(false);
        Time.timeScale = 1f;
        UiBlocker.Set(this, false);
    }

    private void QuitToMainMenu()
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(FadeAndLoad());
    }

    private IEnumerator FadeAndLoad()
    {
        if (fade != null)
        {
            fade.gameObject.SetActive(true);
            fade.blocksRaycasts = true;
            float startVolume = AudioListener.volume;
            for (float t = 0f; t < fadeOutTime; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / fadeOutTime);
                fade.alpha = k;
                AudioListener.volume = startVolume * (1f - k);
                yield return null;
            }
            fade.alpha = 1f;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene); // GameSession saves on unload
    }

    private void Click()
    {
        if (uiAudio != null && clickClip != null) uiAudio.PlayOneShot(clickClip);
    }
}
