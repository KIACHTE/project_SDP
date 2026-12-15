using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Barely-there camera life for the menu shot: slow handheld drift plus a slight parallax
/// toward the mouse, like a camera on a tripod being nudged.
/// </summary>
public class MenuCameraDrift : MonoBehaviour
{
    [SerializeField] private float positionAmount = 0.04f;
    [SerializeField] private float rotationAmount = 0.35f;
    [SerializeField] private float speed = 0.12f;
    [SerializeField] private float mouseParallax = 1.2f;
    [SerializeField] private float mouseSmoothing = 2f;

    private Vector3 basePos;
    private Quaternion baseRot;
    private Vector2 mouse;
    private float seed;

    private void Awake()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        seed = Random.value * 50f;
    }

    private void LateUpdate()
    {
        float t = Time.time * speed;
        Vector3 p = new Vector3(Noise(0f, t), Noise(10f, t), Noise(20f, t) * 0.5f) * positionAmount;
        Vector3 r = new Vector3(Noise(30f, t), Noise(40f, t), Noise(50f, t) * 0.5f) * rotationAmount;

        Vector2 target = Vector2.zero;
        if (Mouse.current != null && Screen.width > 0)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            target = new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f) * 2f;
            target = Vector2.ClampMagnitude(target, 1.5f);
        }
        mouse = Vector2.Lerp(mouse, target, 1f - Mathf.Exp(-mouseSmoothing * Time.deltaTime));

        transform.localPosition = basePos + p;
        transform.localRotation = baseRot * Quaternion.Euler(r.x - mouse.y * mouseParallax, r.y + mouse.x * mouseParallax, r.z);
    }

    private float Noise(float offset, float t) => (Mathf.PerlinNoise(seed + offset, t) - 0.5f) * 2f;
}
