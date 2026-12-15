using UnityEngine;

/// <summary>
/// Lives in the game scene. Restores the detective's position from the current save,
/// tracks play time and autosaves periodically, on leaving the scene and on quit.
/// If the scene is started directly (no save selected in the main menu), nothing is saved.
/// </summary>
public class GameSession : MonoBehaviour
{
    [SerializeField] private DetectiveFirstPersonController detective;
    [SerializeField] private float autosaveInterval = 60f;

    private float nextAutosave;

    private void Awake()
    {
        AudioListener.volume = GameSettings.MasterVolume; // the menu fades audio out on its way here
        if (detective == null) detective = FindFirstObjectByType<DetectiveFirstPersonController>();
    }

    private void Start()
    {
        SaveData save = SaveSystem.Current;
        if (save != null && save.hasPlayerPose && detective != null)
            detective.Teleport(save.playerPosition, save.playerYaw);
        nextAutosave = Time.unscaledTime + autosaveInterval;
    }

    private void Update()
    {
        if (SaveSystem.Current == null) return;
        SaveSystem.Current.playTimeSeconds += Time.unscaledDeltaTime;
        if (Time.unscaledTime >= nextAutosave)
        {
            Save();
            nextAutosave = Time.unscaledTime + autosaveInterval;
        }
    }

    private void OnApplicationQuit() => Save();
    private void OnDestroy() => Save();

    public void Save()
    {
        SaveData save = SaveSystem.Current;
        if (save == null) return;
        if (detective != null)
        {
            save.hasPlayerPose = true;
            save.playerPosition = detective.SafePosition;
            save.playerYaw = detective.transform.eulerAngles.y;
        }
        save.sceneName = gameObject.scene.name;
        SaveSystem.SaveCurrent();
    }
}
