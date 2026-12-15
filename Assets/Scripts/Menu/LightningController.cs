using System.Collections;
using UnityEngine;

/// <summary>
/// Occasional lightning: a soft, cold wash of light in a few quick strobes. The sky, fog and
/// ambient light brighten with it, then thunder follows after a short delay, as if the strike
/// were some distance away. The flash is kept subtle on purpose and has no shadows: a strong
/// directional light flattened the facades and drew hard shadow edges across the street.
/// The strobes are smoothed (quick rise, slower fall) so the light never pops on or off.
/// </summary>
public class LightningController : MonoBehaviour
{
    [SerializeField] private Light flashLight;
    [SerializeField] private float maxIntensity = 0.55f;
    [Tooltip("How fast the flash rises / falls toward its target (per second).")]
    [SerializeField] private float attackRate = 28f;
    [SerializeField] private float decayRate = 9f;
    [SerializeField] private Vector2 interval = new Vector2(14f, 35f);
    [SerializeField] private Vector2 firstDelay = new Vector2(5f, 10f);

    [Header("Sky")]
    [SerializeField] private Camera skyCamera;
    [SerializeField] private Color skyFlashColor = new Color(0.32f, 0.36f, 0.45f);
    [SerializeField] private Color fogFlashColor = new Color(0.18f, 0.2f, 0.26f);
    [Tooltip("Flat ambient colour at full flash: lifts the shadows evenly instead of relying on the directional light.")]
    [SerializeField] private Color ambientFlashColor = new Color(0.1f, 0.11f, 0.15f);

    [Header("Thunder")]
    [SerializeField] private AudioSource thunderSource;
    [SerializeField] private AudioClip[] thunderClips;
    [SerializeField] private Vector2 thunderDelay = new Vector2(0.6f, 2.8f);
    [SerializeField, Range(0f, 1f)] private float thunderVolume = 0.7f;

    private Color baseSky, baseFog, baseAmbient;
    private float target, current;

    private void Awake()
    {
        if (skyCamera == null) skyCamera = Camera.main;
        baseSky = skyCamera != null ? skyCamera.backgroundColor : Color.black;
        baseFog = RenderSettings.fogColor;
        baseAmbient = RenderSettings.ambientLight;
        if (flashLight != null) flashLight.shadows = LightShadows.None;
        SetFlash(0f);
    }

    private void OnEnable() => StartCoroutine(Loop());

    private void OnDisable()
    {
        target = current = 0f;
        SetFlash(0f);
    }

    private void Update()
    {
        if (current == target && current == 0f) return;
        float rate = target > current ? attackRate : decayRate;
        current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
        if (target == 0f && current < 0.002f) current = 0f;
        SetFlash(current);
    }

    private IEnumerator Loop()
    {
        yield return new WaitForSeconds(Random.Range(firstDelay.x, firstDelay.y));
        while (true)
        {
            yield return Strike();
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
        }
    }

    private IEnumerator Strike()
    {
        float strength = Random.Range(0.55f, 1f);
        StartCoroutine(Thunder(strength));

        int strobes = Random.Range(2, 5);
        for (int i = 0; i < strobes; i++)
        {
            target = strength * Random.Range(0.6f, 1f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.11f));
            target = strength * Random.Range(0.05f, 0.25f);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.22f));
        }
        // afterglow, then let Update ease it out
        target = strength * 0.35f;
        yield return new WaitForSeconds(Random.Range(0.1f, 0.25f));
        target = 0f;
    }

    private IEnumerator Thunder(float strength)
    {
        if (thunderSource == null || thunderClips == null || thunderClips.Length == 0) yield break;
        // stronger (closer) strikes rumble sooner
        yield return new WaitForSeconds(Mathf.Lerp(thunderDelay.y, thunderDelay.x, strength));
        thunderSource.pitch = Random.Range(0.85f, 1.05f);
        thunderSource.PlayOneShot(thunderClips[Random.Range(0, thunderClips.Length)], thunderVolume * Mathf.Lerp(0.6f, 1f, strength));
    }

    private void SetFlash(float k)
    {
        if (flashLight != null)
        {
            flashLight.intensity = maxIntensity * k;
            flashLight.enabled = k > 0.001f;
        }
        if (skyCamera != null) skyCamera.backgroundColor = Color.Lerp(baseSky, skyFlashColor, k);
        RenderSettings.fogColor = Color.Lerp(baseFog, fogFlashColor, k);
        RenderSettings.ambientLight = Color.Lerp(baseAmbient, ambientFlashColor, k);
    }
}
