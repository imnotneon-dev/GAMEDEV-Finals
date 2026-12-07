using System.Collections.Generic;
using UnityEngine;

public class FallPitAudio : MonoBehaviour
{
    private readonly HashSet<PathogenController> triggeredPathogens = new HashSet<PathogenController>();

    private void OnTriggerEnter(Collider other)
    {
        PathogenController pathogen = other.GetComponentInParent<PathogenController>();
        if (pathogen == null && other.attachedRigidbody != null)
            pathogen = other.attachedRigidbody.GetComponentInParent<PathogenController>();

        if (pathogen != null)
        {
            triggeredPathogens.RemoveWhere(p => p == null);
            if (triggeredPathogens.Add(pathogen))
            {
                AudioManager.Instance?.PlayPathogenFall();
            }
            return;
        }

        WhiteBloodCellController player = other.GetComponentInParent<WhiteBloodCellController>();
        if (player != null)
        {
            AudioManager.Instance?.PlayPathogenFall();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PathogenController pathogen = other.GetComponentInParent<PathogenController>();
        if (pathogen != null)
            triggeredPathogens.Remove(pathogen);
    }
}