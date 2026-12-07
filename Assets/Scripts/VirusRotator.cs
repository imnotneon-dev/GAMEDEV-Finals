using UnityEngine;

public class VirusRotator : MonoBehaviour
{
    [Header("Fluid Drift Rotation")]
    [Tooltip("Gentle base rotation speed in degrees per second.")]
    public float driftSpinSpeed = 24f;

    [Tooltip("How much movement velocity slightly speeds up the swirl.")]
    public float velocitySwirlBoost = 5f;

    [Header("Membrane Breathing (Soft Cell Squish/Stretch)")]
    [Tooltip("Subtle rhythmic pulsing so the cell looks soft and alive.")]
    public bool enableMembranePulse = true;
    public float pulseSpeed = 2.6f;
    [Range(0f, 0.15f)] public float pulseAmount = 0.055f;

    [Header("Hydrodynamic Fluid Lean")]
    [Tooltip("Max angle (degrees) the cell leans into the current as it glides.")]
    public float maxFluidTilt = 9f;
    public float tiltResponsiveness = 5f;

    [Tooltip("Optional: assign a child visual mesh. Leave empty to auto-detect.")]
    public Transform visualTarget;

    private Rigidbody rb;
    private Vector3 lastPosition;
    private Vector3 baseVisualScale;
    private Vector3 baseVisualLocalPos;
    private bool hasChildVisual;

    private float spinDirection = 1f;
    private float phaseOffset;
    private float currentYaw;
    private Quaternion currentTilt = Quaternion.identity;

    private void Awake()
    {
        rb = GetComponentInParent<Rigidbody>();

        if (visualTarget == null)
        {
            if (GetComponent<MeshRenderer>() == null && transform.childCount > 0)
                visualTarget = transform.GetChild(0);
            else
                visualTarget = transform;
        }

        hasChildVisual = (visualTarget != transform);
        baseVisualScale = visualTarget.localScale;
        baseVisualLocalPos = visualTarget.localPosition;
    }

    private void Start()
    {
        lastPosition = transform.position;
        phaseOffset = Random.Range(0f, 100f);
        spinDirection = Random.value > 0.5f ? 1f : -1f;
        currentYaw = Random.Range(0f, 360f);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || visualTarget == null)
            return;

        float dt = Time.deltaTime;
        float t = Time.time + phaseOffset;

        // 1. Read planar movement speed without rolling
        Vector3 planarVel;
        if (rb != null)
        {
            planarVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        }
        else
        {
            Vector3 delta = transform.position - lastPosition;
            planarVel = new Vector3(delta.x, 0f, delta.z) / Mathf.Max(dt, 0.0001f);
        }
        lastPosition = transform.position;

        float speed = planarVel.magnitude;

        // 2. Meandering Y-axis current swirl (speeds up & slows down organically)
        float currentWave = 0.65f + 0.35f * Mathf.Sin(t * 1.3f);
        float yawStep = (driftSpinSpeed * currentWave + speed * velocitySwirlBoost) * spinDirection * dt;
        currentYaw = (currentYaw + yawStep) % 360f;

        // 3. Subtle hydrodynamic tilt (leans gently with fluid drag instead of rolling)
        Quaternion targetTilt = Quaternion.identity;
        if (speed > 0.1f)
        {
            Vector3 leanAxis = Vector3.Cross(Vector3.up, planarVel.normalized);
            float tiltAngle = Mathf.Clamp(speed * 1.6f, 0f, maxFluidTilt);
            targetTilt = Quaternion.AngleAxis(tiltAngle, leanAxis);
        }
        currentTilt = Quaternion.Slerp(currentTilt, targetTilt, dt * tiltResponsiveness);

        if (hasChildVisual)
            visualTarget.rotation = currentTilt * Quaternion.Euler(0f, currentYaw, 0f);
        else
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);

        // 4. Soft gelatinous membrane breathing (XZ expands slightly as Y compresses)
        if (enableMembranePulse)
        {
            float wave = Mathf.Sin(t * pulseSpeed);
            float xzScale = 1f + wave * pulseAmount;
            float yScale = 1f - wave * (pulseAmount * 0.8f);
            visualTarget.localScale = new Vector3(
                baseVisualScale.x * xzScale,
                baseVisualScale.y * yScale,
                baseVisualScale.z * xzScale
            );
        }

        // 5. Micro-buoyancy float (only when rotating a child mesh so floor contact stays exact)
        if (hasChildVisual)
        {
            float bobOffset = Mathf.Sin(t * 2.1f) * 0.03f;
            visualTarget.localPosition = baseVisualLocalPos + Vector3.up * bobOffset;
        }
    }
}