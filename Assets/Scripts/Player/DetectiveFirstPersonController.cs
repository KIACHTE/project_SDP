using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// First-person controller for the detective with a filmic camera:
/// damped "camera operator" look, inertial walking, footstep head bob, handheld drift,
/// breathing, lean into strafes/turns, FOV easing, auto-focus depth of field, letterbox bars,
/// and sitting down on a <see cref="DetectiveSeat"/>.
///
/// Hierarchy: Detective (CharacterController + this) / CameraPivot (eye height) / Main Camera.
/// Controls: WASD / left stick to walk, Shift to walk faster, mouse / right stick to look,
/// F / gamepad X to sit or stand. Esc, E (chat) and Tab (AI setup) release the cursor for UI;
/// click the scene to take control back.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class DetectiveFirstPersonController : MonoBehaviour
{
    private enum State { Walking, Transition, Seated }

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Camera cam;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 1.6f;
    [SerializeField] private float fastWalkSpeed = 2.6f;
    [Tooltip("How quickly the detective reaches walking speed (higher = snappier).")]
    [SerializeField] private float acceleration = 5f;
    [Tooltip("How quickly the detective comes to rest (higher = shorter glide).")]
    [SerializeField] private float deceleration = 7f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.07f;
    [SerializeField] private float gamepadLookSpeed = 110f;
    [Tooltip("Damping on the look. Larger values feel like a heavier, operated camera.")]
    [SerializeField] private float lookSmoothTime = 0.08f;
    [SerializeField] private Vector2 pitchLimits = new Vector2(-70f, 75f);

    [Header("Head Bob")]
    [SerializeField] private float strideLength = 0.72f;
    [SerializeField] private float bobVertical = 0.03f;
    [SerializeField] private float bobHorizontal = 0.022f;
    [SerializeField] private float bobRoll = 0.45f;
    [SerializeField] private float bobBlendSpeed = 4f;
    public UnityEvent onFootstep;

    [Header("Handheld Camera")]
    [Tooltip("Idle drift amplitude in degrees.")]
    [SerializeField] private float handheldAmplitude = 0.3f;
    [SerializeField] private float handheldFrequency = 0.3f;
    [SerializeField] private float movingHandheldMultiplier = 1.8f;

    [Header("Breathing")]
    [SerializeField] private float breathAmplitude = 0.006f;
    [SerializeField] private float breathRate = 0.22f;

    [Header("Lean")]
    [SerializeField] private float strafeRoll = 1.5f;
    [SerializeField] private float turnRoll = 0.012f;
    [SerializeField] private float maxRoll = 3f;
    [SerializeField] private float rollSmoothTime = 0.3f;

    [Header("Field of View")]
    [SerializeField] private float baseFov = 50f;
    [SerializeField] private float fastWalkFovBoost = 3.5f;
    [SerializeField] private float fovSmoothTime = 0.5f;

    [Header("Auto-Focus Depth of Field")]
    [SerializeField] private bool autoFocus = true;
    [Tooltip("Lens focal length in mm. Lower = deeper focus, subtler blur.")]
    [SerializeField] private float focalLength = 35f;
    [Tooltip("f-stop. Higher = less blur.")]
    [SerializeField] private float aperture = 5.6f;
    [Tooltip("Focus never comes closer than this, so looking down at nearby objects does not blur the whole frame.")]
    [SerializeField] private float minFocusDistance = 1.3f;
    [SerializeField] private float focusMaxDistance = 8f;
    [SerializeField] private float focusSmoothTime = 0.35f;
    [SerializeField] private LayerMask focusMask = ~0;

    [Header("Letterbox")]
    [SerializeField] private bool letterbox = true;
    [Tooltip("Picture aspect ratio inside the bars, e.g. 2.0 or 2.39 (anamorphic).")]
    [SerializeField] private float targetAspect = 2.0f;
    [SerializeField] private float letterboxIntroTime = 2.5f;

    [Header("Sitting")]
    [SerializeField] private float interactRange = 1.5f;
    [Tooltip("The seat must be within this angle of where the camera is facing.")]
    [SerializeField] private float interactAngle = 55f;
    [SerializeField] private float seatedEyeHeight = 1.18f;
    [SerializeField] private float sitTransitionTime = 1.3f;
    [Tooltip("How far the seated detective can turn left/right from the seat's facing.")]
    [SerializeField] private float seatedYawLimit = 80f;
    [SerializeField] private Vector2 seatedPitchLimits = new Vector2(-55f, 50f);
    public UnityEvent onSit;
    public UnityEvent onStand;

    [Header("Cursor / UI")]
    [SerializeField] private bool startWithCursorLocked = true;

    /// <summary>Current horizontal walking speed in m/s.</summary>
    public float CurrentSpeed { get; private set; }
    public bool IsSeated => state == State.Seated;
    public float WalkSpeed => walkSpeed;

    /// <summary>A standing position that is safe to save/restore (the spot behind the chair while seated).</summary>
    public Vector3 SafePosition => state != State.Walking && currentSeat != null ? currentSeat.StandPosition : transform.position;

    /// <summary>Instantly places the detective (standing) at a position facing a yaw angle.</summary>
    public void Teleport(Vector3 position, float yawDegrees)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        state = State.Walking;
        currentSeat = null;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
        pivotBasePosition.y = standingEyeHeight;
        yaw = targetYaw = yawDegrees;
        yawVelocity = 0f;
        planarVelocity = Vector3.zero;
        controller.enabled = true;
    }

    private CharacterController controller;
    private Vector3 pivotBasePosition;
    private float standingEyeHeight;

    private float targetYaw, yaw, yawVelocity;
    private float targetPitch, pitch, pitchVelocity;
    private Vector3 planarVelocity;
    private float verticalVelocity;

    private float stepPhase;
    private float bobWeight;
    private float roll, rollVelocity;
    private float fovVelocity;
    private float noiseSeed;

    private DepthOfField dof;
    private float focusDistance = 2f, focusVelocity;

    private RectTransform barTop, barBottom;
    private float barProgress;
    private TextMeshProUGUI prompt;
    private float promptAlpha;

    private State state = State.Walking;
    private DetectiveSeat[] seats;
    private DetectiveSeat currentSeat;
    private float transitionT;
    private bool transitionToSeat;
    private Vector3 transitionFrom, transitionTo;
    private float eyeFrom, eyeTo;
    private float seatYaw;

    private bool uiMode;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cam == null) cam = GetComponentInChildren<Camera>();
        if (cameraPivot == null && cam != null) cameraPivot = cam.transform.parent;
        pivotBasePosition = cameraPivot.localPosition;
        standingEyeHeight = pivotBasePosition.y;
        noiseSeed = Random.Range(0f, 100f);

        yaw = targetYaw = transform.eulerAngles.y;
        float p = cameraPivot.localEulerAngles.x;
        pitch = targetPitch = p > 180f ? p - 360f : p;
        cam.fieldOfView = baseFov;
    }

    private void Start()
    {
        seats = FindObjectsByType<DetectiveSeat>(FindObjectsSortMode.None);
        SetUiMode(!startWithCursorLocked || UiBlocker.IsOpen);
        if (autoFocus) SetupDepthOfField();
        CreateOverlay();
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        HandleCursor();

        // Paused (pause menu sets timeScale 0): nothing to simulate. Mathf.SmoothDamp divides
        // by deltaTime in its overshoot check, so running it with dt = 0 turns yaw/roll into NaN.
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool blocked = uiMode || IsAnyInputFieldFocused();

        DetectiveSeat seatInReach = state == State.Walking ? FindSeatInReach() : null;
        if (!blocked && InteractPressed())
        {
            if (state == State.Walking && seatInReach != null) BeginSit(seatInReach);
            else if (state == State.Seated) BeginStand();
        }
        UpdatePrompt(blocked ? null : (state == State.Seated ? "F   STAND UP" : seatInReach != null ? "F   SIT" : null), dt);

        Vector2 look = blocked ? Vector2.zero : ReadLook();
        Vector2 move = blocked || state != State.Walking ? Vector2.zero : ReadMove();
        bool fast = !blocked && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        // --- Look: input moves a target; the camera eases toward it like an operated camera.
        targetYaw += look.x;
        targetPitch -= look.y;
        if (state == State.Walking)
        {
            targetPitch = Mathf.Clamp(targetPitch, pitchLimits.x, pitchLimits.y);
        }
        else
        {
            targetYaw = Mathf.Clamp(targetYaw, seatYaw - seatedYawLimit, seatYaw + seatedYawLimit);
            targetPitch = Mathf.Clamp(targetPitch, seatedPitchLimits.x, seatedPitchLimits.y);
        }
        float smooth = state == State.Transition ? lookSmoothTime * 6f : lookSmoothTime;
        yaw = Mathf.SmoothDamp(yaw, targetYaw, ref yawVelocity, smooth);
        pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, smooth);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float speed = 0f, localStrafe = 0f, settleDip = 0f;
        if (state == State.Walking)
        {
            // --- Move with inertia.
            Vector3 wish = transform.right * move.x + transform.forward * move.y;
            wish = Vector3.ClampMagnitude(wish, 1f) * (fast ? fastWalkSpeed : walkSpeed);
            float rate = wish.sqrMagnitude > planarVelocity.sqrMagnitude ? acceleration : deceleration;
            planarVelocity = Vector3.Lerp(planarVelocity, wish, 1f - Mathf.Exp(-rate * dt));

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            Vector3 v = controller.velocity; v.y = 0f;
            speed = v.magnitude;
            localStrafe = Vector3.Dot(v, transform.right);
        }
        else
        {
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            if (state == State.Transition) settleDip = UpdateTransition(dt);
        }
        CurrentSpeed = speed;

        // --- Footstep bob: one dip per step, one sway per two steps.
        float targetWeight = state == State.Walking && controller.isGrounded ? Mathf.Clamp01(speed / walkSpeed) : 0f;
        bobWeight = Mathf.Lerp(bobWeight, targetWeight, 1f - Mathf.Exp(-bobBlendSpeed * dt));
        float prevStep = Mathf.Floor(stepPhase / Mathf.PI);
        stepPhase += speed * dt / strideLength * Mathf.PI;
        if (Mathf.Floor(stepPhase / Mathf.PI) > prevStep && targetWeight > 0.3f) onFootstep?.Invoke();

        float bobY = -Mathf.Abs(Mathf.Sin(stepPhase)) * bobVertical * bobWeight;
        float bobX = Mathf.Sin(stepPhase) * bobHorizontal * bobWeight;
        float bobZRoll = Mathf.Sin(stepPhase) * bobRoll * bobWeight;

        // --- Handheld drift (always present, stronger while walking).
        float t = Time.time * handheldFrequency;
        float amp = handheldAmplitude * Mathf.Lerp(1f, movingHandheldMultiplier, bobWeight);
        float nPitch = (Mathf.PerlinNoise(noiseSeed, t) - 0.5f) * 2f * amp;
        float nYaw = (Mathf.PerlinNoise(noiseSeed + 17.3f, t) - 0.5f) * 2f * amp;
        float nRoll = (Mathf.PerlinNoise(noiseSeed + 41.9f, t * 0.7f) - 0.5f) * 2f * amp * 0.6f;

        // --- Breathing (fades while walking).
        float breath = Mathf.Sin(Time.time * Mathf.PI * 2f * breathRate) * breathAmplitude * (1f - 0.7f * bobWeight);

        // --- Lean into strafes and turns.
        float targetRoll = -localStrafe / walkSpeed * strafeRoll - yawVelocity * turnRoll;
        targetRoll = Mathf.Clamp(targetRoll, -maxRoll, maxRoll);
        roll = Mathf.SmoothDamp(roll, targetRoll, ref rollVelocity, rollSmoothTime);

        cameraPivot.localPosition = pivotBasePosition + new Vector3(bobX, bobY + breath - settleDip, 0f);
        cameraPivot.localRotation = Quaternion.Euler(pitch + nPitch, nYaw, roll + bobZRoll + nRoll);

        // --- FOV eases open slightly when walking faster.
        float fastAmount = Mathf.Clamp01((speed - walkSpeed) / Mathf.Max(0.01f, fastWalkSpeed - walkSpeed));
        cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, baseFov + fastWalkFovBoost * fastAmount, ref fovVelocity, fovSmoothTime);
    }

    private void LateUpdate()
    {
        if (dof != null && Time.deltaTime > 0f)
        {
            float target = focusMaxDistance;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, focusMaxDistance, focusMask, QueryTriggerInteraction.Ignore))
                target = hit.distance;
            target = Mathf.Max(target, minFocusDistance);
            focusDistance = Mathf.SmoothDamp(focusDistance, target, ref focusVelocity, focusSmoothTime);
            dof.focusDistance.value = focusDistance;
        }

        if (barTop != null) UpdateLetterbox();
    }

    // ---------------------------------------------------------------- sitting

    private DetectiveSeat FindSeatInReach()
    {
        if (seats == null) return null;
        Vector3 fwd = cam.transform.forward; fwd.y = 0f;
        foreach (DetectiveSeat s in seats)
        {
            if (s == null || !s.isActiveAndEnabled) continue;
            Vector3 to = s.transform.position - transform.position; to.y = 0f;
            if (to.magnitude > interactRange) continue;
            if (to.sqrMagnitude > 0.01f && Vector3.Angle(fwd, to) > interactAngle) continue;
            return s;
        }
        return null;
    }

    private void BeginSit(DetectiveSeat seat)
    {
        currentSeat = seat;
        state = State.Transition;
        transitionToSeat = true;
        transitionT = 0f;
        transitionFrom = transform.position;
        transitionTo = seat.SitPosition;
        eyeFrom = pivotBasePosition.y;
        eyeTo = seatedEyeHeight;
        controller.enabled = false;

        seatYaw = targetYaw + Mathf.DeltaAngle(targetYaw, seat.SitYaw);
        targetYaw = seatYaw;
        targetPitch = 6f;
        seat.PlaySit();
        onSit?.Invoke();
    }

    private void BeginStand()
    {
        state = State.Transition;
        transitionToSeat = false;
        transitionT = 0f;
        transitionFrom = transform.position;
        transitionTo = currentSeat.StandPosition;
        eyeFrom = pivotBasePosition.y;
        eyeTo = standingEyeHeight;
        currentSeat.PlayStand();
        onStand?.Invoke();
    }

    /// <returns>Extra downward offset for the "settling into the seat" dip.</returns>
    private float UpdateTransition(float dt)
    {
        transitionT = Mathf.Min(1f, transitionT + dt / sitTransitionTime);
        float s = transitionT * transitionT * (3f - 2f * transitionT);
        transform.position = Vector3.Lerp(transitionFrom, transitionTo, s);
        pivotBasePosition.y = Mathf.Lerp(eyeFrom, eyeTo, s);
        float dip = Mathf.Sin(transitionT * Mathf.PI) * (transitionToSeat ? 0.06f : 0.03f);

        if (transitionT >= 1f)
        {
            if (transitionToSeat)
            {
                state = State.Seated;
            }
            else
            {
                state = State.Walking;
                currentSeat = null;
                controller.enabled = true;
            }
        }
        return dip;
    }

    // ---------------------------------------------------------------- input

    private static bool InteractPressed()
    {
        return (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
    }

    private Vector2 ReadLook()
    {
        Vector2 look = Vector2.zero;
        if (Mouse.current != null) look += Mouse.current.delta.ReadValue() * mouseSensitivity * GameSettings.MouseSensitivity;
        if (Gamepad.current != null) look += Gamepad.current.rightStick.ReadValue() * gamepadLookSpeed * GameSettings.MouseSensitivity * Time.deltaTime;
        if (GameSettings.InvertY) look.y = -look.y;
        return look;
    }

    private static Vector2 ReadMove()
    {
        Vector2 move = Vector2.zero;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x += 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x -= 1f;
        }
        if (Gamepad.current != null) move += Gamepad.current.leftStick.ReadValue();
        return Vector2.ClampMagnitude(move, 1f);
    }

    // ---------------------------------------------------------------- cursor / UI

    private void HandleCursor()
    {
        // Esc (pause menu) and T (AI test panel) are handled by those windows; they report
        // themselves to UiBlocker, and the controller frees the cursor while any is open.
        bool want = UiBlocker.IsOpen;
        if (want != uiMode)
        {
            SetUiMode(want);
        }
        else if (!uiMode && (Cursor.lockState != CursorLockMode.Locked || Cursor.visible) && Application.isFocused)
        {
            // Something else freed the cursor while playing: in the editor, pressing Esc in the
            // Game view always unlocks it (after our own lock when Esc closed the pause menu),
            // and alt-tab does the same in builds. Lock it again as long as no UI is open.
            SetUiMode(false);
        }
    }

    private void SetUiMode(bool on)
    {
        uiMode = on;
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    private static bool IsAnyInputFieldFocused()
    {
        EventSystem es = EventSystem.current;
        if (es == null || es.currentSelectedGameObject == null) return false;
        TMP_InputField tmp = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
        if (tmp != null && tmp.isFocused) return true;
        InputField legacy = es.currentSelectedGameObject.GetComponent<InputField>();
        return legacy != null && legacy.isFocused;
    }

    // ---------------------------------------------------------------- depth of field

    private void SetupDepthOfField()
    {
        Volume volume = null;
        foreach (Volume v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (v.isGlobal) { volume = v; break; }
        if (volume == null) return;

        // volume.profile gives a runtime copy, so the profile asset on disk is never changed.
        VolumeProfile profile = volume.profile;
        if (!profile.TryGet(out dof)) dof = profile.Add<DepthOfField>(true);
        dof.active = true;
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focalLength.Override(focalLength);
        dof.aperture.Override(aperture);
        dof.focusDistance.Override(Mathf.Max(focusDistance, minFocusDistance));
    }

    // ---------------------------------------------------------------- overlay: letterbox + prompt

    private void CreateOverlay()
    {
        var go = new GameObject("CinematicOverlay", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100; // below the game's UI panels
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        if (letterbox)
        {
            barTop = CreateBar(go.transform, "Top", 1f);
            barBottom = CreateBar(go.transform, "Bottom", 0f);
        }

        var pgo = new GameObject("InteractPrompt", typeof(RectTransform));
        pgo.transform.SetParent(go.transform, false);
        prompt = pgo.AddComponent<TextMeshProUGUI>();
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.fontSize = 26f;
        prompt.characterSpacing = 18f;
        prompt.color = new Color(0.86f, 0.80f, 0.68f, 0f);
        prompt.raycastTarget = false;
        var rt = (RectTransform)pgo.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 46f);
        rt.sizeDelta = new Vector2(800f, 60f);
    }

    private static RectTransform CreateBar(Transform parent, string name, float edge)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, edge);
        rt.anchorMax = new Vector2(1f, edge);
        rt.pivot = new Vector2(0.5f, edge);
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    private void UpdateLetterbox()
    {
        barProgress = letterboxIntroTime > 0f ? Mathf.Min(1f, barProgress + Time.unscaledDeltaTime / letterboxIntroTime) : 1f;
        float eased = barProgress * barProgress * (3f - 2f * barProgress);

        float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float barFraction = screenAspect < targetAspect ? (1f - screenAspect / targetAspect) * 0.5f : 0f;
        var canvasRect = (RectTransform)barTop.parent;
        float h = canvasRect.rect.height * barFraction * eased;
        barTop.sizeDelta = new Vector2(0f, h);
        barBottom.sizeDelta = new Vector2(0f, h);
    }

    private void UpdatePrompt(string text, float dt)
    {
        if (prompt == null) return;
        if (text != null) prompt.text = text;
        promptAlpha = Mathf.MoveTowards(promptAlpha, text != null ? 0.85f : 0f, dt * 3f);
        Color c = prompt.color; c.a = promptAlpha; prompt.color = c;
    }
}
