using UnityEngine;

/// <summary>
/// Detective's body sounds: footsteps on concrete (synced to the head bob's steps)
/// and a faint coat rustle that follows walking speed.
/// </summary>
[RequireComponent(typeof(DetectiveFirstPersonController))]
public class DetectiveFoley : MonoBehaviour
{
    [Header("Footsteps")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip[] footsteps;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.32f;
    [SerializeField] private Vector2 footstepPitch = new Vector2(0.92f, 1.06f);

    [Header("Coat Rustle")]
    [SerializeField] private AudioSource rustleSource;
    [SerializeField, Range(0f, 1f)] private float rustleMaxVolume = 0.07f;
    [SerializeField] private float rustleFade = 5f;

    private DetectiveFirstPersonController controller;
    private int lastStep = -1;

    private void Awake()
    {
        controller = GetComponent<DetectiveFirstPersonController>();
    }

    private void OnEnable() => controller.onFootstep.AddListener(PlayFootstep);
    private void OnDisable() => controller.onFootstep.RemoveListener(PlayFootstep);

    private void Start()
    {
        if (rustleSource != null)
        {
            rustleSource.volume = 0f;
            rustleSource.loop = true;
            if (rustleSource.clip != null) rustleSource.Play();
        }
    }

    private void Update()
    {
        if (rustleSource == null) return;
        float speed01 = Mathf.Clamp01(controller.CurrentSpeed / Mathf.Max(0.01f, controller.WalkSpeed));
        float target = rustleMaxVolume * speed01;
        rustleSource.volume = Mathf.Lerp(rustleSource.volume, target, 1f - Mathf.Exp(-rustleFade * Time.deltaTime));
    }

    private void PlayFootstep()
    {
        if (footstepSource == null || footsteps == null || footsteps.Length == 0) return;
        // Never repeat the same sample twice in a row.
        int i = Random.Range(0, footsteps.Length);
        if (footsteps.Length > 1 && i == lastStep) i = (i + 1) % footsteps.Length;
        lastStep = i;

        float speed01 = Mathf.Clamp01(controller.CurrentSpeed / Mathf.Max(0.01f, controller.WalkSpeed));
        footstepSource.pitch = Random.Range(footstepPitch.x, footstepPitch.y);
        footstepSource.PlayOneShot(footsteps[i], footstepVolume * Mathf.Lerp(0.7f, 1.1f, speed01) * Random.Range(0.85f, 1f));
    }
}
