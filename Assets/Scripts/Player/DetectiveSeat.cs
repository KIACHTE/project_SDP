using UnityEngine;

/// <summary>
/// Marks a chair the detective can sit on. Place it on the chair root; the chair's forward (+Z)
/// is the direction the sitter faces. Plays chair foley when sitting down / standing up.
/// </summary>
public class DetectiveSeat : MonoBehaviour
{
    [Tooltip("Where the detective's feet/root goes when seated, in the chair's local space.")]
    [SerializeField] private Vector3 sitOffset = new Vector3(0f, 0f, 0.02f);
    [Tooltip("Where the detective ends up after standing, in the chair's local space (behind the chair).")]
    [SerializeField] private Vector3 standOffset = new Vector3(0f, 0f, -0.68f);

    [Header("Foley")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sitClip;
    [SerializeField] private AudioClip standClip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

    public Vector3 SitPosition => transform.TransformPoint(sitOffset);
    public Vector3 StandPosition => transform.TransformPoint(standOffset);
    public float SitYaw => transform.eulerAngles.y;

    public void PlaySit() => Play(sitClip);
    public void PlayStand() => Play(standClip);

    private void Play(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(clip, volume);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(SitPosition + Vector3.up * 0.05f, 0.1f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(StandPosition + Vector3.up * 0.05f, 0.1f);
    }
}
