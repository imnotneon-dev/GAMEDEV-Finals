using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class WhiteBloodCellController : MonoBehaviour
{
    [Header("Movement & Continuous Spin")]
    public float moveSpeed = 5.0f;
    public float normalSpinSpeed = 200f;
    public float normalBumpKnockback = 10f;
    public float maxArenaRadius = 8.4f;

    [Header("Death / Ring-Out Respawn")]
    [Tooltip("Seconds the player stays dead after falling off the arena before respawning.")]
    public float respawnDelay = 3.0f;

    [Header("[C] GULP (Consume & Grow)")]
    public float engulfDuration = 2.5f;
    [Tooltip("Initial size multiplier as soon as [C] GULP is activated.")]
    public float engulfScaleMultiplier = 1.6f;
    [Tooltip("Extra size gained for every pathogen eaten during [C] GULP.")]
    public float engulfGrowthPerEat = 0.1f;
    [Tooltip("Maximum size cap so you never get too huge, even in giant swarms.")]
    public float maxScaleMultiplier = 2.2f;
    public float engulfCooldown = 12.0f;

    [Header("[Q] ZAP (Cursor Blink + Speed Surge + Chain Lightning)")]
    public float qBoostSpeed = 8.5f;
    public float qBoostSpinSpeed = 480f;
    public float qBoostDuration = 5.0f;
    public float qBlinkCooldown = 9.0f;
    public int qChainMaxTargets = 4;
    public float qChainRange = 5.5f;
    public float qChainKnockback = 17.5f;

    [Header("[E] POP (Bio-Mine LMB / Blue Vortex Blast RMB)")]
    public GameObject bioMinePrefab;
    public float mineSpawnHeightY = 0.35f;
    public float vortexPullRadius = 5.6f;
    public float vortexPullDuration = 0.8f;
    public float vortexPullSpeed = 7.5f;
    public float vortexDetonateRadius = 4.4f;
    public float vortexDetonateForce = 20f;
    public float eSkillCooldown = 12.0f;

    [Header("[X] CELL SHOCK (Ultimate)")]
    public float ultCooldown = 30.0f;
    public float cellShockRadius = 13f;
    public float cellShockForce = 28f;
    [Tooltip("Allows [X] CELL SHOCK to instantly eliminate O.M.G. bosses caught in the blast.")]
    public bool ultInstakillsOmgBoss = true;

    public bool IsEngulfActive { get; private set; }
    public bool IsAimingSkillE => isAimingSkillE;
    public Vector3 BaseScale => baseScale;

    public Vector3 CurrentTargetScale
    {
        get
        {
            if (!IsEngulfActive) return baseScale;
            return baseScale * Mathf.Clamp(currentEngulfMultiplier, 1f, maxScaleMultiplier);
        }
    }

    private Rigidbody rb;
    private Camera mainCam;
    private Vector3 moveInput;
    private Vector3 baseScale;
    private float baseGroundY = 0.7f;
    private float baseColliderRadius = 0.5f;
    private Vector3 respawnPosition = new Vector3(0f, 0.7f, 0f);

    private bool isAimingSkillE;
    private bool isRespawning;
    private bool hasBlinkChainCharge;

    private float currentEngulfMultiplier = 1f;
    private readonly HashSet<PathogenController> swallowedThisGulp = new HashSet<PathogenController>();
    private Coroutine deflateRoutine;

    private float engulfTimer;
    private float engulfCooldownTimer;
    private float qBoostTimer;
    private float qBlinkCooldownTimer;
    private float eSkillCooldownTimer;
    private float ultCooldownTimer;
    private float slowTimer;
    private float currentSlowMultiplier = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        baseScale = transform.localScale;
        baseGroundY = Mathf.Max(0.5f, transform.position.y);
        respawnPosition = new Vector3(0f, baseGroundY, 0f);

        SphereCollider sphere = GetComponentInChildren<SphereCollider>();
        if (sphere != null)
            baseColliderRadius = sphere.radius * Mathf.Max(baseScale.x, baseScale.y, baseScale.z);
        else
            baseColliderRadius = Mathf.Max(baseScale.x, baseScale.y, baseScale.z) * 0.5f;

        mainCam = Camera.main;
    }

    private void OnDisable()
    {
        SetPlayerVisible(true);
        if (rb != null)
            rb.isKinematic = false;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
            return;

        if (isRespawning)
            return;

        TickTimers();

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        float h = 0f;
        float v = 0f;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
        }
        moveInput = new Vector3(h, 0f, v).normalized;

        float spinRate = qBoostTimer > 0f ? qBoostSpinSpeed : normalSpinSpeed;
        transform.Rotate(0f, spinRate * Time.deltaTime, 0f, Space.World);

        bool engulfUnlocked = SkillUpgradeManager.Instance == null || SkillUpgradeManager.Instance.IsUnlocked(SkillType.Engulf);
        bool blinkUnlocked = SkillUpgradeManager.Instance == null || SkillUpgradeManager.Instance.IsUnlocked(SkillType.Blink);
        bool bioTechUnlocked = SkillUpgradeManager.Instance == null || SkillUpgradeManager.Instance.IsUnlocked(SkillType.BioTech);
        bool ultUnlocked = SkillUpgradeManager.Instance == null || SkillUpgradeManager.Instance.IsUnlocked(SkillType.Ult);

        if (kb != null)
        {
            if (kb.cKey.wasPressedThisFrame && engulfUnlocked && engulfCooldownTimer <= 0f && !IsEngulfActive)
            {
                ActivateEngulf();
            }

            if (kb.qKey.wasPressedThisFrame && blinkUnlocked && qBlinkCooldownTimer <= 0f)
            {
                ActivateCursorBlink();
            }

            if (kb.eKey.wasPressedThisFrame && bioTechUnlocked && eSkillCooldownTimer <= 0f)
            {
                isAimingSkillE = !isAimingSkillE;
                if (isAimingSkillE)
                {
                    VFXManager.Instance?.PlayPopArmEffect(transform.position);
                    AudioManager.Instance?.PlayPopArm();
                }
            }

            if (kb.xKey.wasPressedThisFrame && ultUnlocked && ultCooldownTimer <= 0f)
            {
                TriggerCellShockUltimate();
            }
        }

        if (isAimingSkillE && bioTechUnlocked && mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                PlaceBioMineAtCursor();
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                TriggerCytokineVortex();
            }
        }

        if (SkillUpgradeManager.Instance != null)
        {
            SkillUpgradeManager.Instance.UpdateLiveSkillState(
                engulfCooldownTimer,
                qBlinkCooldownTimer,
                eSkillCooldownTimer,
                ultCooldownTimer
            );
        }
    }

    private void FixedUpdate()
    {
        if (Time.timeScale <= 0f || isRespawning || (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded))
            return;

        // Recover cleanly if physics ever launches the cell out of camera bounds
        Vector3 pos = transform.position;
        if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z)
            || pos.y > 6.5f || pos.y < -5.5f
            || new Vector2(pos.x, pos.z).magnitude > 22f)
        {
            StartCoroutine(MitosisRespawnRoutine());
            return;
        }

        if (IsEngulfActive)
        {
            ElevateForCurrentScale();
            CheckEngulfOverlap();
        }

        float activeSpeed = (qBoostTimer > 0f ? qBoostSpeed : moveSpeed) * currentSlowMultiplier;
        float clampedVelY = Mathf.Clamp(rb.linearVelocity.y, -25f, 1.5f);
        Vector3 targetVel = new Vector3(moveInput.x * activeSpeed, clampedVelY, moveInput.z * activeSpeed);
        Vector3 blendedVel = Vector3.Lerp(new Vector3(rb.linearVelocity.x, clampedVelY, rb.linearVelocity.z), targetVel, 12f * Time.fixedDeltaTime);

        Vector2 flatVel = Vector2.ClampMagnitude(new Vector2(blendedVel.x, blendedVel.z), 22f);
        rb.linearVelocity = new Vector3(flatVel.x, clampedVelY, flatVel.y);
    }

    private float GetGroundedYForCurrentScale()
    {
        float mult = IsEngulfActive ? Mathf.Clamp(currentEngulfMultiplier, 1f, maxScaleMultiplier) : 1f;
        float scaledRadius = baseColliderRadius * mult;
        // Keep the bottom of the scaled sphere cleanly above floor y=0 so it never clips into FallPit
        return Mathf.Max(baseGroundY, scaledRadius + 0.08f);
    }

    private void ElevateForCurrentScale()
    {
        float minY = GetGroundedYForCurrentScale();
        if (transform.position.y > -0.15f && transform.position.y < minY)
        {
            Vector3 lifted = new Vector3(transform.position.x, minY, transform.position.z);
            transform.position = lifted;
            rb.position = lifted;
            if (rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            Physics.SyncTransforms();
        }
    }

    private void CheckEngulfOverlap()
    {
        float engulfHitRadius = Mathf.Max(0.85f, baseColliderRadius * 1.35f) * currentEngulfMultiplier;
        Collider[] hits = Physics.OverlapSphere(transform.position, engulfHitRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                SwallowPathogen(pathogen);
            }
        }
    }

    private void SwallowPathogen(PathogenController pathogen)
    {
        if (pathogen == null || pathogen.IsEliminated) return;

        if (swallowedThisGulp.Add(pathogen))
        {
            currentEngulfMultiplier = Mathf.Min(currentEngulfMultiplier + engulfGrowthPerEat, maxScaleMultiplier);
            transform.localScale = CurrentTargetScale;
            ElevateForCurrentScale();
            // Prevent PhysX depenetration from launching the player upward when scaling up
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Min(rb.linearVelocity.y, 0f), rb.linearVelocity.z);
        }

        VFXManager.Instance?.PlayGulpSwallowEffect(pathogen.transform.position);
        AudioManager.Instance?.PlayGulpSwallow();
        pathogen.OnEngulfedByPlayer(transform.position);
    }

    private void TickTimers()
    {
        float dt = Time.deltaTime;

        if (engulfCooldownTimer > 0f) engulfCooldownTimer = Mathf.Max(0f, engulfCooldownTimer - dt);
        if (qBlinkCooldownTimer > 0f) qBlinkCooldownTimer = Mathf.Max(0f, qBlinkCooldownTimer - dt);
        if (eSkillCooldownTimer > 0f) eSkillCooldownTimer = Mathf.Max(0f, eSkillCooldownTimer - dt);
        if (ultCooldownTimer > 0f) ultCooldownTimer = Mathf.Max(0f, ultCooldownTimer - dt);

        if (qBoostTimer > 0f)
        {
            qBoostTimer = Mathf.Max(0f, qBoostTimer - dt);
            if (qBoostTimer <= 0f)
            {
                hasBlinkChainCharge = false;
                VFXManager.Instance?.StopZapChargedAura();
            }
        }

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
                EndEngulf();
            }
        }
    }

    private void ActivateEngulf()
    {
        if (deflateRoutine != null)
        {
            StopCoroutine(deflateRoutine);
            deflateRoutine = null;
        }

        swallowedThisGulp.Clear();
        IsEngulfActive = true;
        currentEngulfMultiplier = Mathf.Clamp(engulfScaleMultiplier, 1f, maxScaleMultiplier);
        engulfTimer = engulfDuration;
        engulfCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.EngulfCooldown
            : engulfCooldown;

        transform.localScale = CurrentTargetScale;
        ElevateForCurrentScale();
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        VFXManager.Instance?.SetGulpGlowActive(true);
        AudioManager.Instance?.PlayGulpStart();
    }

    private void EndEngulf()
    {
        IsEngulfActive = false;
        currentEngulfMultiplier = 1f;
        swallowedThisGulp.Clear();

        VFXManager.Instance?.CancelChompPulse();
        VFXManager.Instance?.SetGulpGlowActive(false);

        if (deflateRoutine != null)
            StopCoroutine(deflateRoutine);
        deflateRoutine = StartCoroutine(DeflateToNormalRoutine());
    }

    private IEnumerator DeflateToNormalRoutine()
    {
        Vector3 startScale = transform.localScale;
        float duration = 0.22f;
        float elapsed = 0f;

        while (elapsed < duration && !IsEngulfActive)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            transform.localScale = Vector3.Lerp(startScale, baseScale, eased);
            yield return null;
        }

        if (!IsEngulfActive)
            transform.localScale = baseScale;

        deflateRoutine = null;
    }

    private void ActivateCursorBlink()
    {
        if (!TryGetCursorArenaPoint(out Vector3 targetPos))
            return;

        Vector3 oldPos = transform.position;
        Vector3 newPos = new Vector3(targetPos.x, GetGroundedYForCurrentScale(), targetPos.z);

        qBlinkCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.BlinkCooldown
            : qBlinkCooldown;
        qBoostTimer = qBoostDuration;
        hasBlinkChainCharge = true;

        rb.position = newPos;
        transform.position = newPos;
        rb.linearVelocity = Vector3.zero;
        Physics.SyncTransforms();

        VFXManager.Instance?.PlayZapBlinkEffect(oldPos, newPos, qBoostDuration);
        AudioManager.Instance?.PlayZapBlink();
    }

    private void TriggerChainShockFromFirstHit(PathogenController firstTarget)
    {
        hasBlinkChainCharge = false;
        VFXManager.Instance?.StopZapChargedAura();
        AudioManager.Instance?.PlayZapChain();

        List<PathogenController> chained = new List<PathogenController> { firstTarget };
        List<Vector3> arcPoints = new List<Vector3>
        {
            transform.position,
            firstTarget.transform.position
        };

        PathogenController current = firstTarget;
        PathogenController[] allPathogens = FindObjectsByType<PathogenController>();

        while (chained.Count < qChainMaxTargets)
        {
            PathogenController nextClosest = null;
            float bestDist = qChainRange;

            for (int i = 0; i < allPathogens.Length; i++)
            {
                PathogenController candidate = allPathogens[i];
                if (candidate == null || candidate.IsEliminated || chained.Contains(candidate))
                    continue;

                float d = Vector3.Distance(
                    new Vector3(current.transform.position.x, 0f, current.transform.position.z),
                    new Vector3(candidate.transform.position.x, 0f, candidate.transform.position.z)
                );

                if (d <= bestDist)
                {
                    bestDist = d;
                    nextClosest = candidate;
                }
            }

            if (nextClosest == null)
                break;

            chained.Add(nextClosest);
            arcPoints.Add(nextClosest.transform.position);
            current = nextClosest;
        }

        for (int i = 0; i < chained.Count; i++)
        {
            PathogenController target = chained[i];
            if (target == null || target.IsEliminated) continue;

            VFXManager.Instance?.PlayZapChainLightning(arcPoints[i], arcPoints[i + 1]);

            Vector3 knockSource = arcPoints[i];
            target.ReceiveSkillImpact(knockSource, qChainKnockback, instantClearSpecials: false);
        }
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

        VFXManager.Instance?.PlayPopMinePlantEffect(spawnPos);
        AudioManager.Instance?.PlayPopMinePlant();
    }

    private void TriggerCytokineVortex()
    {
        isAimingSkillE = false;
        eSkillCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.BioTechCooldown
            : eSkillCooldown;

        StartCoroutine(CytokineVortexRoutine());
    }

    private IEnumerator CytokineVortexRoutine()
    {
        VFXManager.Instance?.StartPopVortexPullEffect(transform, vortexPullRadius, vortexPullDuration);

        float elapsed = 0f;
        while (elapsed < vortexPullDuration)
        {
            if (CellInfectionDomination.Instance != null && CellInfectionDomination.Instance.IsGameEnded)
                yield break;

            elapsed += Time.fixedDeltaTime;
            Vector3 center = transform.position;

            Collider[] pullHits = Physics.OverlapSphere(center, vortexPullRadius);
            for (int i = 0; i < pullHits.Length; i++)
            {
                PathogenController pathogen = pullHits[i].GetComponentInParent<PathogenController>();
                if (pathogen != null && !pathogen.IsEliminated)
                {
                    pathogen.ApplyVortexPull(center, vortexPullSpeed);
                }
            }

            yield return new WaitForFixedUpdate();
        }

        Vector3 blastCenter = transform.position;
        VFXManager.Instance?.PlayPopVortexBlastCircle(blastCenter, vortexDetonateRadius);
        AudioManager.Instance?.PlayPopVortexBlast();

        Collider[] blastHits = Physics.OverlapSphere(blastCenter, vortexDetonateRadius);
        for (int i = 0; i < blastHits.Length; i++)
        {
            PathogenController pathogen = blastHits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(blastCenter, vortexDetonateForce, instantClearSpecials: false);
            }
        }
    }

    private void TriggerCellShockUltimate()
    {
        ultCooldownTimer = SkillUpgradeManager.Instance != null
            ? SkillUpgradeManager.Instance.UltCooldown
            : ultCooldown;

        VFXManager.Instance?.PlayCellShockUltEffect(transform.position, cellShockRadius);
        AudioManager.Instance?.PlayCellShockUlt();

        HashSet<PathogenController> processed = new HashSet<PathogenController>();
        Collider[] hits = Physics.OverlapSphere(transform.position, cellShockRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen == null || pathogen.IsEliminated || !processed.Add(pathogen))
                continue;

            if (ultInstakillsOmgBoss && IsOmgBoss(pathogen))
            {
                VFXManager.Instance?.PlayPopVortexBlastCircle(pathogen.transform.position, 3.2f);
                pathogen.ReceiveSkillImpact(transform.position, cellShockForce * 4f, instantClearSpecials: true);
                pathogen.OnEngulfedByPlayer(transform.position);
            }
            else
            {
                pathogen.ReceiveSkillImpact(transform.position, cellShockForce, instantClearSpecials: true);
            }
        }
    }

    private bool IsOmgBoss(PathogenController pathogen)
    {
        string objName = pathogen.gameObject.name;
        return objName.IndexOf("OMG", System.StringComparison.OrdinalIgnoreCase) >= 0
            || objName.IndexOf("O.M.G", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private bool TryGetCursorArenaPoint(out Vector3 clampedPoint)
    {
        if (mainCam == null)
            mainCam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

        Mouse mouse = Mouse.current;
        if (mainCam == null || mouse == null)
        {
            clampedPoint = transform.position;
            return false;
        }

        Vector2 mouseScreenPos = mouse.position.ReadValue();
        Ray ray = mainCam.ScreenPointToRay(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
        Plane arenaPlane = new Plane(Vector3.up, new Vector3(0f, mineSpawnHeightY, 0f));

        if (arenaPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            float scaleMult = CellInfectionDomination.Instance != null
                ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
                : 1f;
            float safeRadius = maxArenaRadius * scaleMult * 0.90f;
            Vector2 flat = Vector2.ClampMagnitude(new Vector2(hitPoint.x, hitPoint.z), safeRadius);
            clampedPoint = new Vector3(flat.x, mineSpawnHeightY, flat.y);
            return true;
        }

        clampedPoint = transform.position;
        return false;
    }

    public void ApplyExternalKnockback(Vector3 force)
    {
        if (isRespawning || IsEngulfActive) return;
        Vector3 clampedForce = Vector3.ClampMagnitude(new Vector3(force.x, 0f, force.z), 20f);
        rb.AddForce(clampedForce, ForceMode.Impulse);
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (isRespawning || IsEngulfActive) return;
        currentSlowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void AddUltimateCharge(int amount) { }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount > 0)
        {
            ContactPoint contact = collision.GetContact(0);
            float speed = collision.relativeVelocity.magnitude;
            VFXManager.Instance?.PlayBumpEffect(contact.point, contact.normal, speed);
            AudioManager.Instance?.PlayBump(speed);
        }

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
            if (IsActuallyOffPlatform())
            {
                StartCoroutine(MitosisRespawnRoutine());
            }
            return;
        }

        if (IsEngulfActive)
            HandlePathogenContact(other.gameObject);
    }

    private bool IsActuallyOffPlatform()
    {
        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        float rimRadius = maxArenaRadius * scaleMult + 0.15f;
        float flatDist = new Vector2(transform.position.x, transform.position.z).magnitude;

        // Only count as fallen off if the cell is actually outside the platform edge or dropped below floor y=0
        return transform.position.y < -0.15f || flatDist > rimRadius;
    }

    private void HandlePathogenContact(GameObject target)
    {
        if (isRespawning) return;

        PathogenController pathogen = target.GetComponentInParent<PathogenController>();
        if (pathogen == null || pathogen.IsEliminated) return;

        if (IsEngulfActive)
        {
            SwallowPathogen(pathogen);
            return;
        }

        if (hasBlinkChainCharge)
        {
            TriggerChainShockFromFirstHit(pathogen);
            return;
        }

        pathogen.ReceiveSkillImpact(transform.position, normalBumpKnockback, instantClearSpecials: false);
    }

    private void SetPlayerVisible(bool visible)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = visible;
    }

    private IEnumerator MitosisRespawnRoutine()
    {
        if (isRespawning) yield break;
        isRespawning = true;
        isAimingSkillE = false;

        if (IsEngulfActive)
            EndEngulf();

        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;
        SetPlayerVisible(false);

        Vector3 beaconPos = new Vector3(respawnPosition.x, 0.18f, respawnPosition.z);
        float elapsed = 0f;
        float pulseTimer = 0.5f;

        while (elapsed < respawnDelay)
        {
            elapsed += Time.deltaTime;
            pulseTimer += Time.deltaTime;

            if (pulseTimer >= 0.55f)
            {
                pulseTimer = 0f;
                VFXManager.Instance?.SpawnExpandingRing(beaconPos, 0.25f, 1.35f, 0.50f, new Color(0.25f, 0.95f, 1f, 1f), 0.18f);
            }

            yield return null;
        }

        rb.position = respawnPosition;
        transform.position = respawnPosition;
        transform.localScale = baseScale;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        Physics.SyncTransforms();
        SetPlayerVisible(true);

        VFXManager.Instance?.PlayPopArmEffect(respawnPosition);
        AudioManager.Instance?.PlayPopMinePlant();

        isRespawning = false;
    }
}