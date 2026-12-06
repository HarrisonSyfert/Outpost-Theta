using UnityEngine;

// This attack runs independently of pathfinding and does not stop the Spewer moving.
public class SpewerAttack : MonoBehaviour
{
    public float range = 6f;
    public float damage = 23f;
    public float cooldown = 4f;
    private float nextShot;
    private float nextSearch;
    private SpewerVisual visual;

    private void Awake() => visual = GetComponent<SpewerVisual>();

    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused) || Time.time < nextShot || Time.time < nextSearch) return;
        nextSearch = Time.time + 0.25f;
        StructureHealth target = FindRandomTower();
        if (target == null) return;
        if (visual != null) visual.AimAt(target.transform.position);
        Vector3 origin = visual != null ? visual.MuzzlePosition : transform.position;
        AcidProjectile.Launch(origin, target, damage);
        nextShot = Time.time + Mathf.Max(0.01f, cooldown);
    }

    private StructureHealth FindRandomTower()
    {
        StructureHealth chosen = null;
        int eligibleCount = 0;
        float maximumDistance = range * range;
        foreach (StructureHealth candidate in FindObjectsByType<StructureHealth>(FindObjectsSortMode.None))
        {
            // Barricades are defenses, and plasma fences do not have StructureHealth.
            if (candidate.CurrentHealth <= 0f || candidate.Type == TowerType.Barricade) continue;
            Vector3 offset = candidate.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance <= maximumDistance)
            {
                eligibleCount++;
                if (Random.Range(0, eligibleCount) == 0) chosen = candidate;
            }
        }
        return chosen;
    }
}
