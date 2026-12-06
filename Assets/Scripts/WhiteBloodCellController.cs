using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class WhiteBloodCellController : MonoBehaviour
{
    [Header("Movement & Continuous Spin")]
    public float moveSpeed = 5.0f;
    public float normalSpinSpeed = 200f;
    public float normalBumpKnockback = 10f;
    public float maxArenaRadius = 8.4f;

    [Header("C: Engulf (Consume Pathogens)")]
    public float engulfDuration = 2.5f;
    public float engulfScaleMultiplier = 1.45f;
    public float engulfCooldown = 7.0f;

    [Header("Q: Cursor Blink + 5s Speed Surge")]
    public float qBoostSpeed = 8.5f;
    public float qBoostSpinSpeed = 480f;
    public float qBoostDuration = 5.0f;
    public float qBlinkCooldown = 6.0f;

    [Header("E: Bio-Mine (LMB) / Membrane Pulse (RMB)")]
    public GameObject bioMinePrefab;
    public float mineSpawnHeightY = 0.35f;
    public float pulseRadius = 4.2f;
    public float pulseKnockback = 17f;
    public float eSkillCooldown = 12.0f;

    [Header("X: Cell Shock Ultimate")]
    public int killsRequiredForUlt = 20;
    public float cellShockRadius = 12f;
    public float cellShockForce = 26f;

    public bool IsEngulfActive { get; private set; }

    private Rigidbody rb;
    private Camera mainCam;
    private Vector3 moveInput;
    private Vector3 baseScale;
    private Vector3 respawnPosition = new Vector3(0f, 0.7f, 0f);

    private bool isAimingSkillE;
    private bool isRespawning;

    private float engulfTimer;
    private float engulfCooldownTimer;
    private float qBoostTimer;
    private float qBlinkCooldownTimer;
    private float eSkillCooldownTimer;
    private float slowTimer;
    private float currentSlowMultiplier = 1f;
    private int currentUltCharge;

    private int ActiveUltKillsRequired =>
        SkillUpgradeManager.Instance != null ? SkillUpgradeManager.Instance.UltKillsRequired : killsRequiredForUlt;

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

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        moveInput = new Vector3(h, 0f, v).normalized;

        float spinRate = qBoostTimer > 0f ? qBoostSpinSpeed : normalSpinSpeed;
        transform.Rotate(0f, spinRate * Time.deltaTime, 0f, Space.World);

        if (Input.GetKeyDown(KeyCode.C) && engulfCooldownTimer <= 0f && !IsEngulfActive)
        {
            ActivateEngulf();
        }

        if (Input.GetKeyDown(KeyCode.Q) && qBlinkCooldownTimer <= 0f)
        {
            ActivateCursorBlink();
        }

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

        if (Input.GetKeyDown(KeyCode.X) && currentUltCharge >= ActiveUltKillsRequired)
        {
            TriggerCellShockUltimate();
        }

        if (SkillUpgradeManager.Instance != null)
        {
            SkillUpgradeManager.Instance.UpdateLiveSkillState(
                engulfCooldownTimer,
                qBlinkCooldownTimer,
                eSkillCooldownTimer,
                currentUltCharge
            );
        }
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

    private void ActivateEngulf()
    {
        IsEngulfActive = true;
        engulfTimer = engulfDuration;
        engulfCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.EngulfCooldown
            : engulfCooldown;
        transform.localScale = baseScale * engulfScaleMultiplier;
    }

    private void ActivateCursorBlink()
    {
        if (!TryGetCursorArenaPoint(out Vector3 targetPos))
            return;

        qBlinkCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.BlinkCooldown
            : qBlinkCooldown;
        qBoostTimer = qBoostDuration;

        transform.position = new Vector3(targetPos.x, transform.position.y, targetPos.z);
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    private void PlaceBioMineAtCursor()
    {
        isAimingSkillE = false;
        eSkillCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.BioTechCooldown
            : eSkillCooldown;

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
        eSkillCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.BioTechCooldown
            : eSkillCooldown;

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
        currentUltCharge = Mathf.Min(ActiveUltKillsRequired, currentUltCharge + amount);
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

        pathogen.ReceiveSkillImpact(transform.position, normalBumpKnockback, instantClearSpecials: false);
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
}