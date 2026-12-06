using UnityEngine;

public class BioMine : MonoBehaviour
{
    public float armDelay = 0.25f;
    public float blastRadius = 4.5f;
    public float blastForce = 20f;
    public float lifetime = 18f;

    private float spawnTime;
    private bool detonated;

    private void Start()
    {
        spawnTime = Time.time;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (detonated || Time.time - spawnTime < armDelay) return;

        if (other.CompareTag("Enemy") || other.GetComponentInParent<PathogenController>() != null)
        {
            Detonate();
        }
    }

    public void Detonate()
    {
        if (detonated) return;
        detonated = true;

        Collider[] hits = Physics.OverlapSphere(transform.position, blastRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            PathogenController pathogen = hits[i].GetComponentInParent<PathogenController>();
            if (pathogen != null && !pathogen.IsEliminated)
            {
                pathogen.ReceiveSkillImpact(transform.position, blastForce, instantClearSpecials: true);
            }
        }

        Destroy(gameObject);
    }
}