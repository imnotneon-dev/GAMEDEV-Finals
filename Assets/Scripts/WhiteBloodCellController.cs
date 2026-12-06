using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Rigidbody))]
public class WhiteBloodCellController : MonoBehaviour
{
    [Header("Movement & Continuous Spin")]
    public float moveSpeed = 5.0f;
    public float normalSpinSpeed = 200f;
    public float normalBumpKnockback = 10f;
    public float maxArenaRadius = 8.4f;

    [Header("Space: Belly-Flop Tornado Slam")]
    public float tornadoDuration = 0.8f;
    public float tornadoSpinSpeed = 950f;
    public float hopHeight = 1.1f;
    public float hopSlamRadius = 3.2f;
    public float hopSlamForce = 18f;
    public float spaceCooldown = 4.0f;

    [Header("C: Engulf (Consume Pathogens)")]
    public float engulfDuration = 2.5f;
    public float engulfScaleMultiplier = 1.45f;
    public float engulfCooldown = 6.0f;

    [Header("Q: Cursor Blink + 5s Speed Surge")]
    public float qBoostSpeed = 8.5f;
    public float qBoostSpinSpeed = 480f;
    public float qBoostDuration = 5.0f;
    public float qBlinkCooldown = 7.0f;

    [Header("E: Bio-Mine (LMB) / Membrane Pulse (RMB)")]
    public GameObject bioMinePrefab;
    public float mineSpawnHeightY = 0.35f;
    public float pulseRadius = 4.2f;
    public float pulseKnockback = 17f;
    public float eSkillCooldown = 5.0f;

    [Header("X: Cell Shock Ultimate")]
    public int killsRequiredForUlt = 10;
    public float cellShockRadius = 12f;
    public float cellShockForce = 26f;

    [Header("Optional HUD")]
    public TMP_Text abilitiesHudText;

    public bool IsEngulfActive { get; private set; }

    private Rigidbody rb;
    private Camera mainCam;
    private Vector3 moveInput;
    private Vector3 baseScale;
    private Vector3 respawnPosition = new Vector3(0f, 0.7f, 0f);

    private bool isTornadoSpinning;
    private bool isAimingSkillE;
    private bool isRespawning;

    private float spaceCooldownTimer;
    private float engulfTimer;
    private float engulfCooldownTimer;
    private float qBoostTimer;
    private float qBlinkCooldownTimer;
    private float eSkillCooldownTimer;
    private float slowTimer;
    private float currentSlowMultiplier = 1f;
    private int currentUltCharge;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        baseScale = transform.localScale;
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
            return;

        if (isRespawning)
            return;

        TickTimers();

        // Movement input (WASD / Arrow keys)
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(h, 0f, v).normalized;

        // Continuous visual spin around Y-axis
        float spinRate = isTornadoSpinning
            ? tornadoSpinSpeed
            : (qBoostTimer > 0f ? qBoostSpinSpeed : normalSpinSpeed);
        transform.Rotate(0f, spinRate * Time.deltaTime, 0f, Space.World);

        // SPACE: Belly-Flop Tornado Slam
        if (Input.GetKeyDown(KeyCode.Space) && spaceCooldownTimer <= 0f && !isTornadoSpinning)
        {
            StartCoroutine(BellyFlopTornadoRoutine());
        }

        // C: Engulf
        if (Input.GetKeyDown(KeyCode.C) && engulfCooldownTimer <= 0f && !IsEngulfActive)
        {
            ActivateEngulf();
        }

        // Q: Cursor Blink Teleport + 5-Second Speed Boost
        if (Input.GetKeyDown(KeyCode.Q) && qBlinkCooldownTimer <= 0f)
        {
            ActivateCursorBlink();
        }

        // E: Toggle Dual-Cast Aiming (LMB = Bio-Mine, RMB = Membrane Pulse)
        if (Input.GetKeyDown(KeyCode.E) && eSkillCooldownTimer <= 0f)
        {
            isAimingSkillE = !isAimingSkillE;
        }

        if (isAimingSkillE)
        {
            if (Input.GetMouseButtonDown(0))
            {
                PlaceBioMineAtCursor();
            }
            else if (Input.GetMouseButtonDown(1))
            {
                TriggerMembranePulse();
            }
        }

        // X: Cell Shock Ultimate
        if (Input.GetKeyDown(KeyCode.X) && currentUltCharge >= killsRequiredForUlt)
        {
            TriggerCellShockUltimate();
        }

        UpdateHudText();
    }

    private void FixedUpdate()
    {
        if (isRespawning || (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded))
            return;

        if (IsEngulfActive)
            CheckEngulfOverlap();

        float activeSpeed = (qBoostTimer > 0f ? qBoostSpeed : moveSpeed) * currentSlowMultiplier;
        Vector3 targetVel = new Vector3(moveInput.x * activeSpeed, rb.linearVelocity.y, moveInput.z * activeSpeed);
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, targetVel, 12f * Time.fixedDeltaTime);
    }

    private void CheckEngulfOverlap()
    {
        float engulfHitRadius = 0.85f * engulfScaleMultiplier;
        Collider[] hits = Physics.OverlapSphere(transform.position, engulfHitRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.OnEngulfedByPlayer(transform.position);
            }
        }
    }

    private void TickTimers()
    {
        float dt = Time.deltaTime;

        if (spaceCooldownTimer > 0f) spaceCooldownTimer = Mathf.Max(0f, spaceCooldownTimer - dt);
        if (engulfCooldownTimer > 0f) engulfCooldownTimer = Mathf.Max(0f, engulfCooldownTimer - dt);
        if (qBlinkCooldownTimer > 0f) qBlinkCooldownTimer = Mathf.Max(0f, qBlinkCooldownTimer - dt);
        if (eSkillCooldownTimer > 0f) eSkillCooldownTimer = Mathf.Max(0f, eSkillCooldownTimer - dt);
        if (qBoostTimer > 0f) qBoostTimer = Mathf.Max(0f, qBoostTimer - dt);

        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            if (slowTimer <= 0f)
                currentSlowMultiplier = 1f;
        }

        if (IsEngulfActive)
        {
            engulfTimer -= dt;
            if (engulfTimer <= 0f)
            {
                IsEngulfActive = false;
                transform.localScale = baseScale;
            }
        }
    }

    private IEnumerator BellyFlopTornadoRoutine()
    {
        isTornadoSpinning = true;
        spaceCooldownTimer = spaceCooldown;

        float groundY = transform.position.y;

        // 1. Higher upward hop so you see the rise and apex spin
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 8.5f, rb.linearVelocity.z);
        yield return new WaitForSeconds(0.35f);

        // 2. Visible downward fall (~0.18s) into the belly-flop slam
        float fallTimeout = 0.6f;
        while (transform.position.y > groundY + 0.08f && fallTimeout > 0f)
        {
            fallTimeout -= Time.fixedDeltaTime;
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -11f, rb.linearVelocity.z);
            yield return new WaitForFixedUpdate();
        }

        // 3. Ground impact: knock nearby pathogens outward at floor level
        Vector3 slamCenter = new Vector3(transform.position.x, 0.5f, transform.position.z);
        Collider[] hits = Physics.OverlapSphere(slamCenter, hopSlamRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(slamCenter, hopSlamForce, instantClearSpecials: false);
            }
        }

        StartCoroutine(PlaySlamVisualEffect(slamCenter));

        yield return new WaitForSeconds(0.15f);
        isTornadoSpinning = false;
    }

    private IEnumerator PlaySlamVisualEffect(Vector3 center)
    {
        // Detect the exact top surface of the arena floor (ignoring triggers)
        float ringY = 0.25f;
        Vector3 rayOrigin = new Vector3(center.x, transform.position.y + 1.5f, center.z);
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            ringY = hit.point.y + 0.06f;
        }

        // Build a hollow neon shockwave ring using LineRenderer
        GameObject ringObj = new GameObject("SlamShockwaveRing");
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        int segments = 48;
        lr.positionCount = segments;
        lr.loop = true;
        lr.useWorldSpace = true;

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
        lr.material = new Material(unlitShader);

        Color neonCyan = new Color(0f, 0.96f, 1f, 1f) * 2.8f;
        lr.startColor = neonCyan;
        lr.endColor = neonCyan;

        Vector3 targetScale = IsEngulfActive ? baseScale * engulfScaleMultiplier : baseScale;
        float duration = 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            float currentRadius = Mathf.Lerp(0.4f, hopSlamRadius, t);
            float lineWidth = Mathf.Lerp(0.28f, 0.02f, t);
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(
                    center.x + Mathf.Cos(angle) * currentRadius,
                    ringY,
                    center.z + Mathf.Sin(angle) * currentRadius
                );
                lr.SetPosition(i, pos);
            }

            // Landing squash-and-stretch on the White Blood Cell
            float squash = Mathf.Sin(t * Mathf.PI) * 0.25f;
            transform.localScale = new Vector3(
                targetScale.x * (1f + squash),
                targetScale.y * (1f - squash * 0.8f),
                targetScale.z * (1f + squash)
            );

            yield return null;
        }

        transform.localScale = targetScale;
        Destroy(ringObj);
    }

    private void ActivateEngulf()
    {
        IsEngulfActive = true;
        engulfTimer = engulfDuration;
        engulfCooldownTimer = engulfCooldown;
        transform.localScale = baseScale * engulfScaleMultiplier;
    }

    private void ActivateCursorBlink()
    {
        if (!TryGetCursorArenaPoint(out Vector3 targetPos))
            return;

        qBlinkCooldownTimer = qBlinkCooldown;
        qBoostTimer = qBoostDuration; // 5-second speed boost after teleporting

        transform.position = new Vector3(targetPos.x, transform.position.y, targetPos.z);
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    private void PlaceBioMineAtCursor()
    {
        isAimingSkillE = false;
        eSkillCooldownTimer = eSkillCooldown;

        if (bioMinePrefab == null)
        {
            Debug.LogWarning("WhiteBloodCellController: Bio Mine Prefab is not assigned in the Inspector!");
            return;
        }

        Vector3 spawnPos;
        if (TryGetCursorArenaPoint(out Vector3 cursorPos))
        {
            spawnPos = new Vector3(cursorPos.x, mineSpawnHeightY, cursorPos.z);
        }
        else
        {
            spawnPos = new Vector3(transform.position.x, mineSpawnHeightY, transform.position.z);
        }

        Instantiate(bioMinePrefab, spawnPos, Quaternion.identity);
    }

    private void TriggerMembranePulse()
    {
        isAimingSkillE = false;
        eSkillCooldownTimer = eSkillCooldown;

        Collider[] hits = Physics.OverlapSphere(transform.position, pulseRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(transform.position, pulseKnockback, instantClearSpecials: false);
            }
        }
    }

    private void TriggerCellShockUltimate()
    {
        currentUltCharge = 0;

        Collider[] hits = Physics.OverlapSphere(transform.position, cellShockRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(transform.position, cellShockForce, instantClearSpecials: true);
            }
        }
    }

    // Mathematical plane raycast so triggers/colliders never block cursor targeting
    private bool TryGetCursorArenaPoint(out Vector3 clampedPoint)
    {
        if (mainCam == null)
            mainCam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

        if (mainCam == null)
        {
            clampedPoint = transform.position;
            return false;
        }

        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        Plane arenaPlane = new Plane(Vector3.up, new Vector3(0f, mineSpawnHeightY, 0f));

        if (arenaPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            Vector2 flat = Vector2.ClampMagnitude(new Vector2(hitPoint.x, hitPoint.z), maxArenaRadius);
            clampedPoint = new Vector3(flat.x, mineSpawnHeightY, flat.y);
            return true;
        }

        clampedPoint = transform.position;
        return false;
    }

    public void ApplyExternalKnockback(Vector3 force)
    {
        if (isRespawning || IsEngulfActive) return;
        rb.AddForce(force, ForceMode.Impulse);
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (isRespawning || IsEngulfActive) return;
        currentSlowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void AddUltimateCharge(int amount)
    {
        currentUltCharge = Mathf.Min(killsRequiredForUlt, currentUltCharge + amount);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandlePathogenContact(collision.gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (IsEngulfActive)
            HandlePathogenContact(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isRespawning) return;

        if (other.name == "FallPit" || other.CompareTag("FallPit"))
        {
            StartCoroutine(MitosisRespawnRoutine());
            return;
        }

        if (IsEngulfActive)
            HandlePathogenContact(other.gameObject);
    }

    private void HandlePathogenContact(GameObject target)
    {
        if (isRespawning) return;

        PathogenController pathogen = target.GetComponentInParent<PathogenController>();
        if (pathogen == null || pathogen.IsEliminated) return;

        if (IsEngulfActive)
        {
            pathogen.OnEngulfedByPlayer(transform.position);
            return;
        }

        float activeKnockback = isTornadoSpinning
            ? Mathf.Max(normalBumpKnockback, hopSlamForce)
            : normalBumpKnockback;

        pathogen.ReceiveSkillImpact(transform.position, activeKnockback, instantClearSpecials: false);
    }

    private IEnumerator MitosisRespawnRoutine()
    {
        isRespawning = true;
        rb.linearVelocity = Vector3.zero;
        yield return new WaitForSeconds(1.2f);
        transform.position = respawnPosition;
        rb.linearVelocity = Vector3.zero;
        isRespawning = false;
    }

    private void UpdateHudText()
    {
        if (abilitiesHudText == null) return;

        string spaceStr = spaceCooldownTimer > 0f ? $"[SPACE] {spaceCooldownTimer:F1}s" : "[SPACE] SLAM";
        string cStr = IsEngulfActive ? $"[C] EATING ({engulfTimer:F1}s)" : (engulfCooldownTimer > 0f ? $"[C] {engulfCooldownTimer:F1}s" : "[C] ENGULF");
        string qStr = qBoostTimer > 0f ? $"[Q] BOOST {qBoostTimer:F1}s" : (qBlinkCooldownTimer > 0f ? $"[Q] {qBlinkCooldownTimer:F1}s" : "[Q] BLINK+BOOST");
        string eStr = isAimingSkillE ? "[E] LMB:MINE | RMB:PULSE" : (eSkillCooldownTimer > 0f ? $"[E] {eSkillCooldownTimer:F1}s" : "[E] BIO-TECH");
        string xStr = currentUltCharge >= killsRequiredForUlt ? "[X] CELL SHOCK READY!" : $"[X] {currentUltCharge}/{killsRequiredForUlt}";

        abilitiesHudText.text = $"{spaceStr}   |   {cStr}   |   {qStr}   |   {eStr}   |   {xStr}";
    }
}