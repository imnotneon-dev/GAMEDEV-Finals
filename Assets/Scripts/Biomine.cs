using UnityEngine;

public class BioMine : MonoBehaviour
{
    [Header("[E] POP Bio-Mine Settings")]
    public float armDelay = 0.25f;
    public float maxLifetime = 12f;
    public float explosionRadius = 4.2f;
    public float explosionForce = 19f;

    private float aliveTimer;
    private bool hasDetonated;

    private void Update()
    {
        if (hasDetonated) return;

        aliveTimer += Time.deltaTime;
        if (aliveTimer >= maxLifetime)
        {
            Detonate();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasDetonated || aliveTimer < armDelay) return;

        PathogenController pathogen = other.GetComponentInParent<PathogenController>();
        if (pathogen != null && !pathogen.IsEliminated)
        {
            Detonate();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasDetonated || aliveTimer < armDelay) return;

        PathogenController pathogen = collision.gameObject.GetComponentInParent<PathogenController>();
        if (pathogen != null && !pathogen.IsEliminated)
        {
            Detonate();
        }
    }

    public void Detonate()
    {
        if (hasDetonated) return;
        hasDetonated = true;

        VFXManager.Instance?.PlayPopVortexBlastCircle(transform.position, explosionRadius);
        AudioManager.Instance?.PlayPopVortexBlast();

        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(transform.position, explosionForce, instantClearSpecials: false);
            }
        }

        Destroy(gameObject);
    }
}