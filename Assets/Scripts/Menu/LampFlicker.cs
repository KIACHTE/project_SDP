using System.Collections;
using UnityEngine;

/// <summary>
/// Old street lamp behaviour: a gentle constant pulse, and every so often a nervous twitch
/// (rapid stutter or a brief sag). Drives the lights, the glowing glass, the light cone
/// and the buzz volume together, with a small electrical tick on stutters.
/// </summary>
public class LampFlicker : MonoBehaviour
{
    [SerializeField] private Light[] lights;
    [SerializeField] private Renderer[] emissiveRenderers;
    [SerializeField] private Renderer beamRenderer;

    [Header("Pulse")]
    [SerializeField] private float pulseAmount = 0.07f;
    [SerializeField] private float pulseSpeed = 0.9f;

    [Header("Twitch")]
    [SerializeField] private Vector2 twitchInterval = new Vector2(5f, 16f);
    [SerializeField, Range(0f, 1f)] private float sagChance = 0.35f;

    [Header("Audio")]
    [SerializeField] private AudioSource buzz;
    [SerializeField] private AudioSource sparkSource;
    [SerializeField] private AudioClip[] sparkClips;
    [SerializeField, Range(0f, 1f)] private float sparkVolume = 0.25f;

    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BeamIntensityId = Shader.PropertyToID("_Intensity");

    private float[] baseIntensity;
    private Color[] baseEmission;
    private float baseBeam;
    private float baseBuzz;
    private MaterialPropertyBlock block;
    private float twitchLevel = 1f;
    private float seed;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        seed = Random.value * 100f;
        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i].intensity;
        baseEmission = new Color[emissiveRenderers.Length];
        for (int i = 0; i < emissiveRenderers.Length; i++) baseEmission[i] = emissiveRenderers[i].sharedMaterial.GetColor(EmissionId);
        if (beamRenderer != null) baseBeam = beamRenderer.sharedMaterial.GetFloat(BeamIntensityId);
        if (buzz != null) baseBuzz = buzz.volume;
    }

    private void OnEnable() => StartCoroutine(TwitchLoop());

    private void Update()
    {
        float pulse = 1f + (Mathf.PerlinNoise(seed, Time.time * pulseSpeed) - 0.5f) * 2f * pulseAmount;
        Apply(pulse * twitchLevel);
    }

    private IEnumerator TwitchLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(twitchInterval.x, twitchInterval.y));

            if (Random.value < sagChance)
            {
                // brief brown-out: dims, hangs, recovers
                float depth = Random.Range(0.35f, 0.65f);
                yield return Ramp(1f, depth, Random.Range(0.08f, 0.2f));
                yield return new WaitForSeconds(Random.Range(0.1f, 0.5f));
                yield return Ramp(depth, 1f, Random.Range(0.2f, 0.5f));
            }
            else
            {
                // stutter: rapid drops toward dark with ticks
                int flicks = Random.Range(2, 7);
                for (int i = 0; i < flicks; i++)
                {
                    twitchLevel = Random.Range(0f, 0.35f);
                    Spark();
                    yield return new WaitForSeconds(Random.Range(0.03f, 0.1f));
                    twitchLevel = Random.Range(0.75f, 1.05f);
                    yield return new WaitForSeconds(Random.Range(0.04f, 0.18f));
                }
                twitchLevel = 1f;
            }
        }
    }

    private IEnumerator Ramp(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            twitchLevel = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        twitchLevel = to;
    }

    private void Apply(float level)
    {
        for (int i = 0; i < lights.Length; i++) lights[i].intensity = baseIntensity[i] * level;
        for (int i = 0; i < emissiveRenderers.Length; i++)
        {
            emissiveRenderers[i].GetPropertyBlock(block);
            block.SetColor(EmissionId, baseEmission[i] * Mathf.Max(0.02f, level));
            emissiveRenderers[i].SetPropertyBlock(block);
        }
        if (beamRenderer != null)
        {
            beamRenderer.GetPropertyBlock(block);
            block.SetFloat(BeamIntensityId, baseBeam * level);
            beamRenderer.SetPropertyBlock(block);
        }
        if (buzz != null) buzz.volume = baseBuzz * Mathf.Lerp(0.3f, 1f, level);
    }

    private void Spark()
    {
        if (sparkSource == null || sparkClips == null || sparkClips.Length == 0) return;
        sparkSource.pitch = Random.Range(0.85f, 1.15f);
        sparkSource.PlayOneShot(sparkClips[Random.Range(0, sparkClips.Length)], sparkVolume * Random.Range(0.6f, 1f));
    }
}
