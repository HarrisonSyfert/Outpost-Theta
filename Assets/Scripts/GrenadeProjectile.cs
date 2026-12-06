using UnityEngine;

public class GrenadeProjectile : MonoBehaviour
{
    private Vector3 start;
    private Vector3 destination;
    private float damage;
    private float radius;
    private float duration;
    private float elapsed;
    private bool plasma;
    private EnemyHealth primaryTarget;
    private float primaryBonus;
    private EnemyDamageType damageType;

    public static void Launch(Vector3 origin, Vector3 target, float damage, float radius, float travelTime, bool plasma = false, EnemyHealth primaryTarget = null, float primaryBonus = 0f, EnemyDamageType damageType = EnemyDamageType.Explosive, bool respectTargetHeight = false)
    {
        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bool heavyWarhead = primaryBonus > 0f;
        grenade.name = heavyWarhead ? "Heavy Warhead" : plasma ? "Plasma Grenade" : "Grenade Projectile";
        grenade.transform.position = origin;
        grenade.transform.localScale = Vector3.one * (heavyWarhead ? 0.65f : 0.25f);
        EffectColors.Apply(grenade, heavyWarhead ? new Color(1f, 0.35f, 0.05f) : plasma ? Color.cyan : new Color(0.2f, 0.25f, 0.1f));
        Object.Destroy(grenade.GetComponent<Collider>());
        GrenadeProjectile projectile = grenade.AddComponent<GrenadeProjectile>();
        projectile.start = origin;
        projectile.destination = new Vector3(target.x, respectTargetHeight ? target.y + 0.1f : 0.1f, target.z);
        projectile.damage = damage;
        projectile.radius = radius;
        projectile.duration = Mathf.Max(0.01f, travelTime);
        projectile.plasma = plasma;
        projectile.primaryTarget = primaryTarget;
        projectile.primaryBonus = primaryBonus;
        projectile.damageType = damageType;
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            Destroy(gameObject);
            return;
        }
        if (GameManager.Instance.WavePaused) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * (4f * t * (1f - t) * 2f);
        if (t < 1f) return;

        Explode();
    }

    private void Explode()
    {
        string impactSound = primaryBonus > 0f ? "Warhead Detonation" : radius >= 3.5f ? "Artillery Detonation" : "Plasma Detonation";
        GameSoundEmitter.PlayAt(destination, impactSound);
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            Vector3 offset = enemy.transform.position - destination;
            offset.y = 0f;
            if (offset.sqrMagnitude <= radius * radius)
                enemy.TakeDamage(damage + (enemy == primaryTarget ? primaryBonus : 0f), damageType);
        }
        GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blast.name = primaryBonus > 0f ? "Heavy Warhead Explosion" : plasma ? "Plasma Explosion" : "Grenade Explosion";
        blast.transform.position = destination;
        blast.transform.localScale = new Vector3(radius * 2f, 0.15f, radius * 2f);
        EffectColors.Apply(blast, primaryBonus > 0f ? new Color(1f, 0.35f, 0.05f) : plasma ? Color.cyan : new Color(1f, 0.45f, 0.05f));
        Destroy(blast.GetComponent<Collider>());
        Destroy(blast, 0.25f);
        Destroy(gameObject);
    }
}
