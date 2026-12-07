using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }

    [Header("Player References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Renderer playerRenderer;
    [SerializeField] private ParticleSystem gulpGlowParticles;
    [SerializeField] private Light gulpPointLight;

    [Header("Optional Asset Store Prefabs (Fallbacks Built-In)")]
    [SerializeField] private GameObject gulpKillAuraPrefab;
    [SerializeField] private GameObject bumpSparkPrefab;

    [Header("Skill Colors")]
    public Color gulpColor = new Color(0.22f, 1f, 0.53f, 1f);       // [C] Bio-Lime
    public Color zapColor = new Color(1f, 0.90f, 0.25f, 1f);        // [Q] Electric Gold
    public Color popBlueColor = new Color(0.05f, 0.88f, 1f, 1f);    // [E] Cryo Light Blue
    public Color cellShockColor = new Color(1f, 0.18f, 0.50f, 1f);  // [X] Hyper Crimson-Magenta
    public Color bumpColor = new Color(0.75f, 0.98f, 1f, 1f);       // Impact Ice-Cyan

    private const float FloorVfxY = 0.16f;

    private Material unlitLineMat;
    private Material additiveParticleMat;
    private Shader transparentShader;
    private Color originalEmissionColor = Color.black;
    private bool hasSavedEmission;

    private WhiteBloodCellController cachedPlayerController;
    private Vector3 cachedPlayerBaseScale;
    private bool hasCachedPlayerScale;

    private Coroutine zapChargeAuraRoutine;
    private Coroutine chompRoutine;
    private Coroutine popPullRoutine;
    private Coroutine cameraShakeRoutine;

    private void Awake()
    {
        Instance = this;
        CreateFallbackMaterials();

        if (playerTransform != null)
        {
            cachedPlayerBaseScale = playerTransform.localScale;
            hasCachedPlayerScale = true;
            cachedPlayerController = playerTransform.GetComponent<WhiteBloodCellController>();
        }
    }

    private void CreateFallbackMaterials()
    {
        Shader lineShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (lineShader == null) lineShader = Shader.Find("Particles/Standard Unlit");
        if (lineShader == null) lineShader = Shader.Find("Sprites/Default");

        transparentShader = Shader.Find("Sprites/Default");
        if (transparentShader == null) transparentShader = lineShader;

        unlitLineMat = new Material(lineShader);
        unlitLineMat.color = Color.white;

        additiveParticleMat = new Material(lineShader);
        additiveParticleMat.color = Color.white;
        if (additiveParticleMat.HasProperty("_Blend"))
            additiveParticleMat.SetFloat("_Blend", 1f);
    }

    // =========================================================
    // [C] GULP — PLAYER GLOW & SWALLOW GROUND AURA
    // =========================================================

    public void SetGulpGlowActive(bool active)
    {
        if (gulpPointLight != null)
            gulpPointLight.intensity = active ? 6.0f : 0f;

        if (gulpGlowParticles != null)
        {
            var main = gulpGlowParticles.main;
            main.startColor = gulpColor;

            if (active && !gulpGlowParticles.isPlaying)
                gulpGlowParticles.Play();
            else if (!active && gulpGlowParticles.isPlaying)
                gulpGlowParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (playerRenderer != null && playerRenderer.material != null)
        {
            Material mat = playerRenderer.material;
            if (mat.HasProperty("_EmissionColor"))
            {
                if (!hasSavedEmission)
                {
                    originalEmissionColor = mat.GetColor("_EmissionColor");
                    hasSavedEmission = true;
                }

                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", active ? gulpColor * 4.5f : originalEmissionColor);
            }
        }
    }

    public void PlayGulpSwallowEffect(Vector3 enemyPosition)
    {
        Vector3 groundPos = new Vector3(enemyPosition.x, FloorVfxY, enemyPosition.z);

        if (gulpKillAuraPrefab != null)
        {
            GameObject aura = Instantiate(gulpKillAuraPrefab, groundPos, Quaternion.identity);
            TintParticleSystems(aura, gulpColor);
            StartCoroutine(AnimateAuraScaleAndDestroy(aura, 0.35f, 1.35f, 0.55f));
        }
        else
        {
            SpawnExpandingRing(groundPos, 0.2f, 2.2f, 0.38f, gulpColor, 0.24f);
            SpawnSparkBurst(enemyPosition + Vector3.up * 0.25f, Vector3.up, gulpColor, 12, 4.5f);
        }

        if (playerTransform != null)
        {
            if (chompRoutine != null) StopCoroutine(chompRoutine);
            chompRoutine = StartCoroutine(PlayerChompPulse());
        }
    }

    public void CancelChompPulse()
    {
        if (chompRoutine != null)
        {
            StopCoroutine(chompRoutine);
            chompRoutine = null;
        }
    }

    private IEnumerator PlayerChompPulse()
    {
        if (playerTransform == null) yield break;

        if (!hasCachedPlayerScale)
        {
            cachedPlayerBaseScale = playerTransform.localScale;
            hasCachedPlayerScale = true;
        }

        if (cachedPlayerController == null)
            cachedPlayerController = playerTransform.GetComponent<WhiteBloodCellController>();

        Vector3 restScale = cachedPlayerController != null
            ? cachedPlayerController.CurrentTargetScale
            : cachedPlayerBaseScale;

        Vector3 maxAllowedScale = cachedPlayerController != null
            ? cachedPlayerController.BaseScale * cachedPlayerController.maxScaleMultiplier
            : cachedPlayerBaseScale * 1.65f;

        Vector3 plumpScale = new Vector3(
            Mathf.Min(restScale.x * 1.15f, maxAllowedScale.x),
            restScale.y * 0.86f,
            Mathf.Min(restScale.z * 1.15f, maxAllowedScale.z)
        );

        float t = 0f;
        while (t < 0.08f && playerTransform != null)
        {
            t += Time.deltaTime;
            playerTransform.localScale = Vector3.Lerp(restScale, plumpScale, t / 0.08f);
            yield return null;
        }

        t = 0f;
        while (t < 0.12f && playerTransform != null)
        {
            t += Time.deltaTime;
            Vector3 currentRest = cachedPlayerController != null
                ? cachedPlayerController.CurrentTargetScale
                : cachedPlayerBaseScale;
            playerTransform.localScale = Vector3.Lerp(plumpScale, currentRest, t / 0.12f);
            yield return null;
        }

        if (playerTransform != null)
        {
            playerTransform.localScale = cachedPlayerController != null
                ? cachedPlayerController.CurrentTargetScale
                : cachedPlayerBaseScale;
        }

        chompRoutine = null;
    }

    // =========================================================
    // [Q] ZAP — BLINK WARP, CHARGED AURA & MULTI-STRAND LIGHTNING
    // =========================================================

    public void PlayZapBlinkEffect(Vector3 fromPos, Vector3 toPos, float buffDuration = 2.5f)
    {
        Vector3 startGround = new Vector3(fromPos.x, FloorVfxY, fromPos.z);
        Vector3 endGround = new Vector3(toPos.x, FloorVfxY, toPos.z);

        SpawnExpandingRing(startGround, 0.3f, 2.4f, 0.28f, zapColor, 0.22f);
        SpawnExpandingRing(endGround, 0.2f, 3.2f, 0.34f, Color.white, 0.28f);
        SpawnSparkBurst(fromPos + Vector3.up * 0.3f, Vector3.up, zapColor, 14, 6f);
        SpawnSparkBurst(toPos + Vector3.up * 0.3f, Vector3.up, zapColor, 20, 7.5f);

        SpawnJaggedLightning(fromPos + Vector3.up * 0.35f, toPos + Vector3.up * 0.35f, zapColor, 0.26f, 0.45f, 2);

        if (playerTransform != null && buffDuration > 0f)
        {
            if (zapChargeAuraRoutine != null) StopCoroutine(zapChargeAuraRoutine);
            zapChargeAuraRoutine = StartCoroutine(ZapChargedPlayerAura(buffDuration));
        }
    }

    public void StopZapChargedAura()
    {
        if (zapChargeAuraRoutine != null)
        {
            StopCoroutine(zapChargeAuraRoutine);
            zapChargeAuraRoutine = null;
        }
    }

    public void PlayZapChainLightning(Vector3 fromPos, Vector3 toPos)
    {
        Vector3 a = fromPos + Vector3.up * 0.4f;
        Vector3 b = toPos + Vector3.up * 0.4f;

        SpawnJaggedLightning(a, b, zapColor, 0.32f, 0.38f, 3);
        SpawnExpandingRing(new Vector3(toPos.x, FloorVfxY, toPos.z), 0.2f, 2.3f, 0.26f, zapColor, 0.24f);
        SpawnSparkBurst(b, Vector3.up, zapColor, 16, 6.5f);
    }

    private IEnumerator ZapChargedPlayerAura(float duration)
    {
        float timer = 0f;
        float arcTick = 0f;

        while (timer < duration && playerTransform != null)
        {
            timer += Time.deltaTime;
            arcTick += Time.deltaTime;

            if (arcTick >= 0.08f)
            {
                arcTick = 0f;
                Vector3 center = playerTransform.position + Vector3.up * 0.35f;
                Vector3 randOffset1 = Random.onUnitSphere * 0.85f;
                randOffset1.y = 0.1f;
                Vector3 randOffset2 = -randOffset1;
                SpawnJaggedLightning(center + randOffset1, center + randOffset2, zapColor, 0.09f, 0.22f, 1);
            }

            yield return null;
        }

        zapChargeAuraRoutine = null;
    }

    // =========================================================
    // [E] POP — LIGHT BLUE BIO-MINE, VORTEX PULL & BLAST CIRCLE
    // =========================================================

    public void PlayPopArmEffect(Vector3 position)
    {
        Vector3 ground = new Vector3(position.x, FloorVfxY, position.z);
        SpawnExpandingRing(ground, 0.4f, 1.9f, 0.25f, popBlueColor, 0.20f);
    }

    public void PlayPopMinePlantEffect(Vector3 position)
    {
        Vector3 ground = new Vector3(position.x, FloorVfxY, position.z);
        SpawnExpandingRing(ground, 0.2f, 2.2f, 0.30f, popBlueColor, 0.24f);
        SpawnSparkBurst(position + Vector3.up * 0.25f, Vector3.up, popBlueColor, 12, 4.5f);
    }

    public void StartPopVortexPullEffect(Transform followTarget, float radius, float duration)
    {
        if (popPullRoutine != null)
            StopCoroutine(popPullRoutine);

        popPullRoutine = StartCoroutine(PopVortexPullRoutine(followTarget, radius, duration));
    }

    private IEnumerator PopVortexPullRoutine(Transform followTarget, float radius, float duration)
    {
        float elapsed = 0f;
        float ringTimer = 0.22f;
        float streamTimer = 0f;

        while (elapsed < duration && followTarget != null)
        {
            elapsed += Time.deltaTime;
            ringTimer += Time.deltaTime;
            streamTimer += Time.deltaTime;

            if (ringTimer >= 0.24f)
            {
                ringTimer = 0f;
                float remaining = Mathf.Max(0.22f, duration - elapsed + 0.08f);
                float ringDuration = Mathf.Min(0.42f, remaining);
                SpawnFollowingRing(followTarget, radius, 0.45f, ringDuration, popBlueColor, 0.32f);
                SpawnFollowingRing(followTarget, radius * 0.65f, 0.3f, ringDuration * 0.85f, Color.Lerp(popBlueColor, Color.white, 0.45f), 0.18f);
            }

            if (streamTimer >= 0.05f)
            {
                streamTimer = 0f;
                for (int s = 0; s < 3; s++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float dist = Random.Range(radius * 0.55f, radius);
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * dist, 0.25f, Mathf.Sin(angle) * dist);
                    SpawnSuctionStreak(followTarget, offset, popBlueColor, 0.20f);
                }
            }

            yield return null;
        }

        popPullRoutine = null;
    }

    public void PlayPopVortexBlastCircle(Vector3 center, float radius)
    {
        Vector3 ground = new Vector3(center.x, FloorVfxY, center.z);

        SpawnExpandingRing(ground, 0.3f, radius * 1.05f, 0.38f, popBlueColor, 0.36f);
        SpawnExpandingRing(ground, 0.2f, radius * 0.72f, 0.30f, Color.white, 0.22f);
        SpawnSparkBurst(center + Vector3.up * 0.3f, Vector3.up, popBlueColor, 28, 9f);
    }

    // =========================================================
    // [X] CELL SHOCK — MULTI-LAYER HYPER-NOVA ULTIMATE WAVE
    // =========================================================

    public void PlayCellShockUltEffect(Vector3 center, float arenaRadius = 18f)
    {
        float visibleRadius = Mathf.Clamp(arenaRadius, 7.5f, 10.5f);
        Color goldCore = new Color(1f, 0.86f, 0.35f, 1f);
        Vector3 elevatedGround = new Vector3(center.x, FloorVfxY + 0.14f, center.z);

        SpawnShockwaveDome(center + Vector3.up * 0.25f, visibleRadius, 0.75f, cellShockColor);
        SpawnUltVerticalBeam(center + Vector3.up * 0.2f, 8.5f, 0.55f, cellShockColor, goldCore);

        SpawnUltShockRing(elevatedGround, 0.5f, visibleRadius, 0.85f, cellShockColor, 0.75f);
        SpawnUltShockRing(elevatedGround + Vector3.up * 0.04f, 0.35f, visibleRadius * 0.85f, 0.72f, goldCore, 0.52f);
        SpawnUltShockRing(elevatedGround + Vector3.up * 0.08f, 0.25f, visibleRadius * 0.65f, 0.55f, Color.white, 0.38f);

        int spokeCount = 10;
        for (int i = 0; i < spokeCount; i++)
        {
            float angle = (i / (float)spokeCount) * Mathf.PI * 2f + Random.Range(-0.12f, 0.12f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 start = center + Vector3.up * 0.45f + dir * 0.5f;
            Vector3 end = center + Vector3.up * 0.45f + dir * (visibleRadius * 0.92f);
            Color boltCol = (i % 2 == 0) ? cellShockColor : goldCore;
            SpawnJaggedLightning(start, end, boltCol, 0.48f, 0.55f, 2);
        }

        SpawnSparkBurst(center + Vector3.up * 0.45f, Vector3.up, cellShockColor, 36, 9.5f);
        SpawnSparkBurst(center + Vector3.up * 0.55f, Vector3.up, goldCore, 24, 7.5f);
        TriggerCameraShake(0.24f, 0.26f);
    }

    private void SpawnShockwaveDome(Vector3 center, float maxRadius, float duration, Color baseColor)
    {
        GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "VFX_CellShockDome";
        dome.transform.position = center;
        dome.transform.localScale = Vector3.one * 0.6f;

        Collider col = dome.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer mr = dome.GetComponent<MeshRenderer>();
        Material mat = new Material(transparentShader);
        mat.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.42f);
        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        StartCoroutine(AnimateShockwaveDomeRoutine(dome, mat, maxRadius * 2f, duration, baseColor));
    }

    private IEnumerator AnimateShockwaveDomeRoutine(GameObject dome, Material mat, float targetDiameter, float duration, Color baseColor)
    {
        float elapsed = 0f;
        while (elapsed < duration && dome != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 2f);

            float d = Mathf.Lerp(0.6f, targetDiameter, eased);
            dome.transform.localScale = new Vector3(d, d * 0.55f, d);

            float alpha = (1f - t) * (1f - t) * 0.44f;
            mat.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

            yield return null;
        }

        if (mat != null) Destroy(mat);
        if (dome != null) Destroy(dome);
    }

    private void SpawnUltVerticalBeam(Vector3 basePos, float height, float duration, Color outerColor, Color coreColor)
    {
        GameObject beamObj = new GameObject("VFX_CellShockBeam");
        LineRenderer lr = beamObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.material = unlitLineMat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.positionCount = 2;
        lr.SetPosition(0, basePos);
        lr.SetPosition(1, basePos + Vector3.up * height);

        StartCoroutine(AnimateUltBeamRoutine(beamObj, lr, duration, outerColor, coreColor));
    }

    private IEnumerator AnimateUltBeamRoutine(GameObject obj, LineRenderer lr, float duration, Color outerColor, Color coreColor)
    {
        float elapsed = 0f;
        while (elapsed < duration && obj != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float alpha = 1f - t;

            lr.widthMultiplier = Mathf.Lerp(2.4f, 0.05f, t);
            lr.startColor = new Color(coreColor.r, coreColor.g, coreColor.b, alpha);
            lr.endColor = new Color(outerColor.r, outerColor.g, outerColor.b, alpha * 0.35f);

            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    private void SpawnUltShockRing(Vector3 center, float startRadius, float endRadius, float duration, Color color, float startWidth)
    {
        GameObject ringObj = new GameObject("VFX_CellShockRing");
        ringObj.transform.position = center;

        LineRenderer lr = SetupRingLineRenderer(ringObj, 64, startWidth);
        StartCoroutine(AnimateUltRingRoutine(ringObj, lr, 64, startRadius, endRadius, duration, color, startWidth));
    }

    private IEnumerator AnimateUltRingRoutine(GameObject obj, LineRenderer lr, int segments, float startR, float endR, float duration, Color color, float startWidth)
    {
        float elapsed = 0f;

        while (elapsed < duration && obj != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 1.8f);

            float r = Mathf.Lerp(startR, endR, eased);
            float alpha = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);

            Color c = new Color(color.r, color.g, color.b, alpha);
            lr.startColor = c;
            lr.endColor = c;
            lr.widthMultiplier = Mathf.Lerp(startWidth, 0.14f, t);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
            }

            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    private void TriggerCameraShake(float duration, float magnitude)
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (cam == null) return;

        if (cameraShakeRoutine != null)
            StopCoroutine(cameraShakeRoutine);

        cameraShakeRoutine = StartCoroutine(CameraShakeRoutine(cam.transform, duration, magnitude));
    }

    private IEnumerator CameraShakeRoutine(Transform camTransform, float duration, float magnitude)
    {
        Vector3 appliedOffset = Vector3.zero;
        float elapsed = 0f;

        while (elapsed < duration && camTransform != null)
        {
            camTransform.localPosition -= appliedOffset;

            elapsed += Time.deltaTime;
            float damper = 1f - Mathf.Clamp01(elapsed / duration);
            Vector2 rnd = Random.insideUnitCircle * (magnitude * damper);
            appliedOffset = new Vector3(rnd.x, rnd.y * 0.6f, 0f);

            camTransform.localPosition += appliedOffset;
            yield return null;
        }

        if (camTransform != null)
            camTransform.localPosition -= appliedOffset;

        cameraShakeRoutine = null;
    }

    // =========================================================
    // BUMP IMPACT EFFECT
    // =========================================================

    public void PlayBumpEffect(Vector3 contactPoint, Vector3 contactNormal, float impactSpeed = 5f)
    {
        float intensity = Mathf.Clamp(impactSpeed / 8f, 0.5f, 1.6f);

        if (bumpSparkPrefab != null)
        {
            Quaternion rot = contactNormal.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(contactNormal)
                : Quaternion.identity;
            GameObject fx = Instantiate(bumpSparkPrefab, contactPoint, rot);
            Destroy(fx, 1.0f);
        }
        else
        {
            int count = Mathf.Max(4, Mathf.RoundToInt(8 * intensity));
            SpawnSparkBurst(contactPoint, contactNormal.sqrMagnitude > 0.001f ? contactNormal : Vector3.up, bumpColor, count, 4.5f * intensity);
            SpawnExpandingRing(new Vector3(contactPoint.x, FloorVfxY, contactPoint.z), 0.12f, 1.1f * intensity, 0.20f, bumpColor, 0.16f);
        }
    }

    // =========================================================
    // PROCEDURAL VFX BUILDERS (RINGS, SUCTION, LIGHTNING & SPARKS)
    // =========================================================

    public void SpawnExpandingRing(Vector3 center, float startRadius, float endRadius, float duration, Color color, float lineWidth = 0.24f)
    {
        GameObject ringObj = new GameObject("VFX_Ring");
        ringObj.transform.position = center;

        LineRenderer lr = SetupRingLineRenderer(ringObj, 48, lineWidth);
        StartCoroutine(AnimateRingRoutine(ringObj, null, lr, 48, startRadius, endRadius, duration, color, lineWidth));
    }

    private void SpawnFollowingRing(Transform followTarget, float startRadius, float endRadius, float duration, Color color, float lineWidth)
    {
        GameObject ringObj = new GameObject("VFX_FollowRing");
        ringObj.transform.position = new Vector3(followTarget.position.x, FloorVfxY, followTarget.position.z);

        LineRenderer lr = SetupRingLineRenderer(ringObj, 48, lineWidth);
        StartCoroutine(AnimateRingRoutine(ringObj, followTarget, lr, 48, startRadius, endRadius, duration, color, lineWidth));
    }

    private LineRenderer SetupRingLineRenderer(GameObject ringObj, int segments, float lineWidth)
    {
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.material = unlitLineMat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.TransformZ;
        ringObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        lr.positionCount = segments;
        lr.widthMultiplier = lineWidth;
        return lr;
    }

    private IEnumerator AnimateRingRoutine(GameObject obj, Transform followTarget, LineRenderer lr, int segments, float startR, float endR, float duration, Color color, float startWidth)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            if (followTarget != null)
                obj.transform.position = new Vector3(followTarget.position.x, FloorVfxY, followTarget.position.z);

            float r = Mathf.Lerp(startR, endR, eased);
            float alpha = startR > endR ? Mathf.Sin(t * Mathf.PI) : (1f - t);

            Color c = new Color(color.r, color.g, color.b, alpha);
            lr.startColor = c;
            lr.endColor = c;
            lr.widthMultiplier = Mathf.Lerp(startWidth, 0.04f, t);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
            }

            yield return null;
        }

        Destroy(obj);
    }

    private void SpawnSuctionStreak(Transform followTarget, Vector3 startOffset, Color color, float duration)
    {
        GameObject streakObj = new GameObject("VFX_SuctionStreak");
        LineRenderer lr = streakObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.material = unlitLineMat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.positionCount = 2;
        lr.widthMultiplier = 0.14f;

        StartCoroutine(AnimateSuctionStreakRoutine(streakObj, lr, followTarget, startOffset, color, duration));
    }

    private IEnumerator AnimateSuctionStreakRoutine(GameObject obj, LineRenderer lr, Transform followTarget, Vector3 startOffset, Color color, float duration)
    {
        float elapsed = 0f;
        Vector3 lastCenter = followTarget != null ? followTarget.position : Vector3.zero;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (followTarget != null)
                lastCenter = followTarget.position;

            float headT = Mathf.Clamp01(t * 1.25f);
            float tailT = Mathf.Clamp01((t - 0.25f) * 1.25f);

            Vector3 headPos = lastCenter + Vector3.Lerp(startOffset, Vector3.up * 0.25f, headT);
            Vector3 tailPos = lastCenter + Vector3.Lerp(startOffset, Vector3.up * 0.25f, tailT);

            lr.SetPosition(0, tailPos);
            lr.SetPosition(1, headPos);

            float alpha = Mathf.Sin(t * Mathf.PI);
            lr.startColor = new Color(color.r, color.g, color.b, 0f);
            lr.endColor = new Color(color.r, color.g, color.b, alpha);

            yield return null;
        }

        Destroy(obj);
    }

    private void SpawnJaggedLightning(Vector3 start, Vector3 end, Color color, float duration, float jitterAmount, int strands)
    {
        for (int s = 0; s < strands; s++)
        {
            GameObject boltObj = new GameObject("VFX_ZapBolt");
            LineRenderer lr = boltObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.material = unlitLineMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;

            int nodes = 10;
            lr.positionCount = nodes;

            bool isCore = (s == 0);
            Color boltColor = isCore ? Color.Lerp(color, Color.white, 0.65f) : color;
            lr.startColor = boltColor;
            lr.endColor = boltColor;
            lr.widthMultiplier = isCore ? 0.24f : 0.14f;

            Vector3 dir = (end - start);
            Vector3 perp = Vector3.Cross(dir.normalized, Vector3.up);
            if (perp.sqrMagnitude < 0.01f) perp = Vector3.right;

            for (int i = 0; i < nodes; i++)
            {
                float frac = i / (float)(nodes - 1);
                Vector3 pos = Vector3.Lerp(start, end, frac);

                if (i > 0 && i < nodes - 1)
                {
                    float offset = Random.Range(-jitterAmount, jitterAmount);
                    float yOffset = Random.Range(-jitterAmount * 0.4f, jitterAmount * 0.4f);
                    pos += perp * offset + Vector3.up * yOffset;
                }

                lr.SetPosition(i, pos);
            }

            StartCoroutine(FadeLightningRoutine(boltObj, lr, boltColor, duration));
        }
    }

    private IEnumerator FadeLightningRoutine(GameObject obj, LineRenderer lr, Color baseColor, float duration)
    {
        float t = 0f;
        float baseWidth = lr.widthMultiplier;

        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = 1f - (t / duration);
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            lr.startColor = c;
            lr.endColor = c;
            lr.widthMultiplier = baseWidth * (0.6f + 0.4f * alpha);
            yield return null;
        }

        Destroy(obj);
    }

    private void SpawnSparkBurst(Vector3 position, Vector3 direction, Color color, int count, float speed)
    {
        GameObject sparkObj = new GameObject("VFX_Sparks");
        sparkObj.transform.position = position;
        if (direction.sqrMagnitude > 0.001f)
            sparkObj.transform.rotation = Quaternion.LookRotation(direction);

        ParticleSystem ps = sparkObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.45f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.50f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startColor = color;
        main.gravityModifier = 0.2f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.15f;

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.35f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLife.color = grad;

        var renderer = sparkObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = additiveParticleMat;

        ps.Play();
        Destroy(sparkObj, 0.95f);
    }

    private void TintParticleSystems(GameObject target, Color tint)
    {
        ParticleSystem[] systems = target.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in systems)
        {
            var main = ps.main;
            main.startColor = tint;
        }
    }

    private IEnumerator AnimateAuraScaleAndDestroy(GameObject aura, float startScale, float endScale, float duration)
    {
        float t = 0f;
        while (t < duration && aura != null)
        {
            t += Time.deltaTime;
            float s = Mathf.Lerp(startScale, endScale, t / duration);
            aura.transform.localScale = Vector3.one * s;
            yield return null;
        }

        if (aura != null) Destroy(aura);
    }
}