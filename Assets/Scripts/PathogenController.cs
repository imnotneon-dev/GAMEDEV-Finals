using UnityEngine;
using UnityEngine.Serialization;

public enum PathogenType
{
    Pip,
    Zip,
    BOMB,
    GLITCH,
    GooPod,
    MITO,
    OMG
}

[RequireComponent(typeof(Rigidbody))]
public class PathogenController : MonoBehaviour
{
    [Header("Pathogen Identity")]
    public PathogenType pathogenType = PathogenType.Pip;
    public int infectionWeight = 1;
    public float mass = 0.7f;
    public float moveSpeed = 4.5f;
    public float arenaRoamRadius = 7.2f;

    [Header("B.O.M.B. (Knockback Bruiser)")]
    public float playerKnockbackForce = 16f;

    [Header("G.L.I.T.C.H. (First-Hit Teleport Dodge)")]
    public int glitchTeleportsRemaining = 1;

    [Header("Goo-Pod (Stationary Spawner & Digestion)")]
    [FormerlySerializedAs("rhinovirusPrefab")]
    public GameObject pipPrefab;
    [FormerlySerializedAs("biofilmSpawnInterval")]
    public float gooPodSpawnInterval = 9f;
    public float digestionRadius = 2.6f;
    public float digestionTimeRequired = 2.5f;

    [Header("M.I.T.O. (Splitter 1 -> 3 -> 9)")]
    public int splitsRemaining = 0;

    [Header("O.M.G. Boss (Timed Viral Eruption)")]
    public GameObject[] omgRandomVirusPrefabs;
    public float omgBurstInterval = 7.0f;
    public int omgBurstCount = 3;
    public float omgBossKnockbackMultiplier = 0.85f;

    public bool IsEliminated { get; private set; }

    private Rigidbody rb;
    private Vector3 baseScale;
    private Vector3 roamTarget;
    private float roamTimer;
    private float knockbackStunTimer;
    private float gooPodSpawnTimer;
    private float digestionProgress;
    private float omgBurstTimer;
    private float lastHitTime;
    private Transform playerTransform;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        baseScale = transform.localScale;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        if (pathogenType == PathogenType.GooPod)
        {
            rb.isKinematic = true;
        }
        else
        {
            PickNewRoamTarget();
        }
    }

    private void Update()
    {
        if (IsEliminated) return;

        if (pathogenType == PathogenType.GooPod)
        {
            HandleGooPodBehavior();
        }
        else if (pathogenType == PathogenType.OMG)
        {
            HandleOmgBossBehavior();
        }
    }

    private void FixedUpdate()
    {
        if (IsEliminated || pathogenType == PathogenType.GooPod) return;

        if (knockbackStunTimer > 0f)
        {
            knockbackStunTimer -= Time.fixedDeltaTime;
            return;
        }

        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        float activeRoamRadius = arenaRoamRadius * scaleMult;

        roamTimer -= Time.fixedDeltaTime;
        Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);

        if (flatPos.magnitude > activeRoamRadius)
        {
            roamTarget = Vector3.zero;
            roamTimer = 1.5f;
        }
        else if (roamTimer <= 0f || Vector3.Distance(flatPos, roamTarget) < 1.2f)
        {
            PickNewRoamTarget();
        }

        Vector3 toTarget = (roamTarget - flatPos).normalized;
        Vector3 currentVel = rb.linearVelocity;

        Vector3 desiredVel = new Vector3(toTarget.x * moveSpeed, currentVel.y, toTarget.z * moveSpeed);
        rb.linearVelocity = Vector3.Lerp(currentVel, desiredVel, 4f * Time.fixedDeltaTime);

        if (toTarget.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toTarget);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, 8f * Time.fixedDeltaTime));
        }
    }

    private void PickNewRoamTarget()
    {
        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        Vector2 randomCircle = Random.insideUnitCircle * (arenaRoamRadius * scaleMult);
        roamTarget = new Vector3(randomCircle.x, 0f, randomCircle.y);
        roamTimer = Random.Range(2.0f, 3.5f);
    }

    private void HandleGooPodBehavior()
    {
        gooPodSpawnTimer += Time.deltaTime;
        if (gooPodSpawnTimer >= gooPodSpawnInterval)
        {
            gooPodSpawnTimer = 0f;
            if (pipPrefab != null)
            {
                float scaleMult = CellInfectionDomination.Instance != null
                    ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
                    : 1f;
                Vector2 offset = Random.insideUnitCircle.normalized * 1.3f;
                Vector3 spawnPos = transform.position + new Vector3(offset.x, 0f, offset.y);
                spawnPos = Vector3.ClampMagnitude(new Vector3(spawnPos.x, 0f, spawnPos.z), arenaRoamRadius * scaleMult);
                spawnPos.y = Mathf.Max(transform.position.y, 1.0f);
                Instantiate(pipPrefab, spawnPos, Quaternion.identity);
            }
        }

        if (playerTransform != null && playerTransform.gameObject.activeInHierarchy)
        {
            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(playerTransform.position.x, 0f, playerTransform.position.z)
            );

            if (dist <= digestionRadius)
            {
                digestionProgress += Time.deltaTime;
                if (digestionProgress >= digestionTimeRequired)
                {
                    Eliminate(grantRewards: true);
                }
            }
            else
            {
                digestionProgress = Mathf.Max(0f, digestionProgress - Time.deltaTime * 0.5f);
            }
        }
    }

    private void HandleOmgBossBehavior()
    {
        omgBurstTimer += Time.deltaTime;

        float timeRemaining = omgBurstInterval - omgBurstTimer;
        if (timeRemaining <= 0.8f && timeRemaining > 0f)
        {
            float pulse = Mathf.Sin(((0.8f - timeRemaining) / 0.8f) * Mathf.PI);
            transform.localScale = baseScale * (1f + pulse * 0.25f);
        }
        else
        {
            transform.localScale = baseScale;
        }

        if (omgBurstTimer >= omgBurstInterval)
        {
            omgBurstTimer = 0f;
            transform.localScale = baseScale;
            EruptRandomViruses();
        }
    }

    private void EruptRandomViruses()
    {
        if (omgRandomVirusPrefabs == null || omgRandomVirusPrefabs.Length == 0) return;

        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        float baseAngle = Random.Range(0f, 360f);

        for (int i = 0; i < omgBurstCount; i++)
        {
            GameObject chosenPrefab = omgRandomVirusPrefabs[Random.Range(0, omgRandomVirusPrefabs.Length)];
            if (chosenPrefab == null) continue;

            float angle = (baseAngle + i * (360f / omgBurstCount)) * Mathf.Deg2Rad;
            Vector3 outwardDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            Vector3 rawPos = transform.position + outwardDir * 1.1f;
            Vector2 clampedFlat = Vector2.ClampMagnitude(new Vector2(rawPos.x, rawPos.z), arenaRoamRadius * scaleMult);
            Vector3 spawnPos = new Vector3(clampedFlat.x, Mathf.Max(transform.position.y, 1.1f), clampedFlat.y);

            GameObject spawned = Instantiate(chosenPrefab, spawnPos, Quaternion.identity);
            Rigidbody spawnedRb = spawned.GetComponent<Rigidbody>();
            if (spawnedRb != null && !spawnedRb.isKinematic)
            {
                spawnedRb.AddForce(outwardDir * 5.5f, ForceMode.Impulse);
            }
        }
    }

    // Smoothly pulls non-stationary pathogens inward during [E] RMB Cytokine Vortex
    public void ApplyVortexPull(Vector3 vortexCenter, float pullSpeed)
    {
        if (IsEliminated || pathogenType == PathogenType.GooPod || rb.isKinematic)
            return;

        knockbackStunTimer = 0.15f;
        Vector3 toCenter = vortexCenter - transform.position;
        toCenter.y = 0f;

        if (toCenter.magnitude > 1.25f)
        {
            float bossScale = pathogenType == PathogenType.OMG ? 0.55f : 1f;
            Vector3 pullVel = toCenter.normalized * (pullSpeed * bossScale);
            rb.linearVelocity = new Vector3(pullVel.x, rb.linearVelocity.y, pullVel.z);
        }
    }

    public void ReceiveSkillImpact(Vector3 sourcePosition, float knockbackForce, bool instantClearSpecials)
    {
        if (IsEliminated || Time.time - lastHitTime < 0.15f) return;
        lastHitTime = Time.time;

        if (pathogenType == PathogenType.GLITCH && glitchTeleportsRemaining > 0 && !instantClearSpecials)
        {
            glitchTeleportsRemaining--;
            TeleportInsideArena();
            return;
        }

        if (pathogenType == PathogenType.GooPod)
        {
            if (instantClearSpecials)
                Eliminate(grantRewards: true);
            return;
        }

        if (pathogenType == PathogenType.MITO && splitsRemaining > 0)
        {
            if (instantClearSpecials)
                Eliminate(grantRewards: true);
            else
                SplitIntoThree();
            return;
        }

        Vector3 pushDir = (transform.position - sourcePosition);
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.001f)
            pushDir = Random.insideUnitSphere;
        pushDir.y = 0f;
        pushDir.Normalize();

        float finalForce = pathogenType == PathogenType.OMG
            ? knockbackForce * omgBossKnockbackMultiplier
            : knockbackForce;

        knockbackStunTimer = 0.5f;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        rb.AddForce(pushDir * finalForce, ForceMode.Impulse);
    }

    private void TeleportInsideArena()
    {
        float scaleMult = CellInfectionDomination.Instance != null
            ? CellInfectionDomination.Instance.CurrentArenaScaleMultiplier
            : 1f;
        float safeRadius = Mathf.Min(arenaRoamRadius * scaleMult * 0.85f, 6.2f * scaleMult);
        Vector2 randomCircle = Random.insideUnitCircle * safeRadius;
        Vector3 candidate = new Vector3(randomCircle.x, Mathf.Max(transform.position.y, 0.8f), randomCircle.y);

        Vector3 currentFlat = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 candidateFlat = new Vector3(candidate.x, 0f, candidate.z);
        if (Vector3.Distance(currentFlat, candidateFlat) < 2.2f * scaleMult)
        {
            candidate = new Vector3(-transform.position.x * 0.75f, candidate.y, -transform.position.z * 0.75f);
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = candidate;
        PickNewRoamTarget();
    }

    public void OnEngulfedByPlayer(Vector3 playerPos)
    {
        if (IsEliminated) return;

        if (pathogenType == PathogenType.OMG)
        {
            ReceiveSkillImpact(playerPos, 26f, instantClearSpecials: false);
            return;
        }

        Eliminate(grantRewards: true);
    }

    private void SplitIntoThree()
    {
        IsEliminated = true;

        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.65f;
            Vector3 spawnPos = transform.position + offset;

            GameObject clone = Instantiate(gameObject, spawnPos, transform.rotation);
            clone.transform.localScale = transform.localScale * 0.7f;

            PathogenController cloneCtrl = clone.GetComponent<PathogenController>();
            cloneCtrl.IsEliminated = false;
            cloneCtrl.splitsRemaining = splitsRemaining - 1;
            cloneCtrl.mass = Mathf.Max(0.45f, mass * 0.7f);
            cloneCtrl.knockbackStunTimer = 0.35f;

            Rigidbody cloneRb = clone.GetComponent<Rigidbody>();
            if (cloneRb != null)
                cloneRb.AddForce(offset.normalized * 6f, ForceMode.Impulse);
        }

        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandlePlayerCollisionEffects(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        HandlePlayerCollisionEffects(collision);
    }

    private void HandlePlayerCollisionEffects(Collision collision)
    {
        if (IsEliminated || !collision.gameObject.CompareTag("Player")) return;

        WhiteBloodCellController player = collision.gameObject.GetComponent<WhiteBloodCellController>();
        if (player == null || player.IsEngulfActive) return;

        if (pathogenType == PathogenType.BOMB)
        {
            Vector3 knockDir = (collision.transform.position - transform.position);
            knockDir.y = 0f;
            player.ApplyExternalKnockback(knockDir.normalized * playerKnockbackForce);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsEliminated) return;

        if (other.name == "FallPit" || other.CompareTag("FallPit"))
        {
            Eliminate(grantRewards: true);
        }
    }

    public void Eliminate(bool grantRewards)
    {
        if (IsEliminated) return;
        IsEliminated = true;

        if (grantRewards)
        {
            if (CellInfectionDomination.Instance != null)
                CellInfectionDomination.Instance.CleanseInfection(CellInfectionDomination.Instance.cleansePerElimination);

            WhiteBloodCellController player = FindAnyObjectByType<WhiteBloodCellController>();
            if (player != null)
                player.AddUltimateCharge(1);
        }

        Destroy(gameObject);
    }
}