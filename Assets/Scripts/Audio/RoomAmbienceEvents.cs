using UnityEngine;

/// <summary>
/// Sparse, distant one-shot events from outside the window (thunder, a far-off siren).
/// Each event type has its own random interval so the room never feels busy or loopy.
/// The looping beds (room tone, rain, lamp hum) are plain AudioSources in the scene.
/// </summary>
public class RoomAmbienceEvents : MonoBehaviour
{
    [System.Serializable]
    public class EventType
    {
        public string name = "Event";
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.3f;
        public Vector2 pitchRange = new Vector2(0.9f, 1.05f);
        [Tooltip("Seconds between occurrences (random in range).")]
        public Vector2 interval = new Vector2(60f, 120f);
        [Tooltip("Seconds before the first occurrence (random in range).")]
        public Vector2 firstDelay = new Vector2(20f, 40f);
        [HideInInspector] public float nextTime;
        [HideInInspector] public int lastClip = -1;
    }

    [SerializeField] private AudioSource source;
    [SerializeField] private EventType[] events = new EventType[0];
    [Tooltip("Minimum quiet gap between any two events, so they never stack up.")]
    [SerializeField] private float minGapBetweenEvents = 20f;

    private float lastEventTime = -999f;

    private void Start()
    {
        foreach (EventType e in events)
            e.nextTime = Time.time + Random.Range(e.firstDelay.x, e.firstDelay.y);
    }

    private void Update()
    {
        if (source == null) return;
        foreach (EventType e in events)
        {
            if (Time.time < e.nextTime || e.clips == null || e.clips.Length == 0) continue;

            if (Time.time - lastEventTime < minGapBetweenEvents)
            {
                e.nextTime = lastEventTime + minGapBetweenEvents + Random.Range(2f, 10f);
                continue;
            }

            int i = Random.Range(0, e.clips.Length);
            if (e.clips.Length > 1 && i == e.lastClip) i = (i + 1) % e.clips.Length;
            e.lastClip = i;

            source.pitch = Random.Range(e.pitchRange.x, e.pitchRange.y);
            source.PlayOneShot(e.clips[i], e.volume * Random.Range(0.75f, 1f));
            lastEventTime = Time.time;
            e.nextTime = Time.time + Random.Range(e.interval.x, e.interval.y);
        }
    }
}
