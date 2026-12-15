using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Player settings (graphics, sound, controls), stored in PlayerPrefs and applied at startup.
/// Graphics quality is applied by tweaking the active URP asset. In the editor, its original
/// values are put back when play mode ends, so the project asset is never left changed.
/// </summary>
public static class GameSettings
{
    public static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH" };

    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyResW = "settings.resW";
    private const string KeyResH = "settings.resH";
    private const string KeyQuality = "settings.quality";
    private const string KeyVSync = "settings.vsync";
    private const string KeyVolume = "settings.masterVolume";
    private const string KeySensitivity = "settings.mouseSensitivity";
    private const string KeyInvertY = "settings.invertY";

    public static bool Fullscreen { get; private set; }
    public static int ResolutionWidth { get; private set; }
    public static int ResolutionHeight { get; private set; }
    /// <summary>0 = Low, 1 = Medium (the project's tuned look), 2 = High.</summary>
    public static int Quality { get; private set; }
    public static bool VSync { get; private set; }
    /// <summary>0..1, applied to AudioListener.volume.</summary>
    public static float MasterVolume { get; private set; }
    /// <summary>Multiplier on the base mouse sensitivity (1 = default).</summary>
    public static float MouseSensitivity { get; private set; }
    public static bool InvertY { get; private set; }

    // the URP asset's own values; "Medium" uses these unchanged
    private static UniversalRenderPipelineAsset urp;
    private static float baseRenderScale, baseShadowDistance;
    private static int baseMsaa, baseVSync;
    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Load();
        ApplyAll();
#if UNITY_EDITOR
        Application.quitting += RestoreProjectDefaults;
#endif
    }

    public static void Load()
    {
        if (loaded) return;
        loaded = true;

        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            baseRenderScale = urp.renderScale;
            baseShadowDistance = urp.shadowDistance;
            baseMsaa = urp.msaaSampleCount;
        }
        baseVSync = QualitySettings.vSyncCount;

        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        ResolutionWidth = PlayerPrefs.GetInt(KeyResW, Screen.currentResolution.width);
        ResolutionHeight = PlayerPrefs.GetInt(KeyResH, Screen.currentResolution.height);
        Quality = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, QualityNames.Length - 1);
        VSync = PlayerPrefs.GetInt(KeyVSync, 1) == 1;
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolume, 0.8f));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySensitivity, 1f), 0.2f, 3f);
        InvertY = PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
    }

    // ---------- setters (each one saves and applies) ----------

    public static void SetDisplay(bool fullscreen, int width, int height)
    {
        Fullscreen = fullscreen;
        ResolutionWidth = width;
        ResolutionHeight = height;
        PlayerPrefs.SetInt(KeyFullscreen, fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(KeyResW, width);
        PlayerPrefs.SetInt(KeyResH, height);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    public static void SetQuality(int level)
    {
        Quality = Mathf.Clamp(level, 0, QualityNames.Length - 1);
        PlayerPrefs.SetInt(KeyQuality, Quality);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    public static void SetVSync(bool on)
    {
        VSync = on;
        PlayerPrefs.SetInt(KeyVSync, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    public static void SetMasterVolume(float v)
    {
        MasterVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        PlayerPrefs.Save();
        AudioListener.volume = MasterVolume;
    }

    public static void SetMouseSensitivity(float m)
    {
        MouseSensitivity = Mathf.Clamp(m, 0.2f, 3f);
        PlayerPrefs.SetFloat(KeySensitivity, MouseSensitivity);
        PlayerPrefs.Save();
    }

    public static void SetInvertY(bool on)
    {
        InvertY = on;
        PlayerPrefs.SetInt(KeyInvertY, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Distinct resolutions the display supports, smallest first.</summary>
    public static List<Vector2Int> AvailableResolutions()
    {
        var list = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            var v = new Vector2Int(r.width, r.height);
            if (!list.Contains(v)) list.Add(v);
        }
        var current = new Vector2Int(ResolutionWidth, ResolutionHeight);
        if (!list.Contains(current)) list.Add(current);
        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }

    // ---------- apply ----------

    public static void ApplyAll()
    {
        ApplyDisplay();
        ApplyGraphics();
        AudioListener.volume = MasterVolume;
    }

    private static void ApplyDisplay()
    {
#if !UNITY_EDITOR
        Screen.SetResolution(ResolutionWidth, ResolutionHeight,
            Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
    }

    private static void ApplyGraphics()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        if (urp == null) return;
        switch (Quality)
        {
            case 0: // Low: lower internal resolution, shorter shadows, no MSAA
                urp.renderScale = Mathf.Min(baseRenderScale, 0.55f);
                urp.shadowDistance = Mathf.Min(baseShadowDistance, 12f);
                urp.msaaSampleCount = 1;
                break;
            case 2: // High: sharper picture and longer shadows
                urp.renderScale = Mathf.Max(baseRenderScale, 0.9f);
                urp.shadowDistance = Mathf.Max(baseShadowDistance, 30f);
                urp.msaaSampleCount = Mathf.Max(baseMsaa, 2);
                break;
            default: // Medium: the project's tuned values
                urp.renderScale = baseRenderScale;
                urp.shadowDistance = baseShadowDistance;
                urp.msaaSampleCount = baseMsaa;
                break;
        }
    }

#if UNITY_EDITOR
    private static void RestoreProjectDefaults()
    {
        if (urp != null)
        {
            urp.renderScale = baseRenderScale;
            urp.shadowDistance = baseShadowDistance;
            urp.msaaSampleCount = baseMsaa;
        }
        QualitySettings.vSyncCount = baseVSync;
        loaded = false;
    }
#endif
}
