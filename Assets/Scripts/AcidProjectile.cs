using UnityEngine;

public class AcidProjectile : MonoBehaviour
{
    private StructureHealth target;
    private float damage;
    private float elapsed;
    private Vector3 origin;
    private const float TravelTime = 1f;

    public static void Launch(Vector3 origin, StructureHealth target, float damage)
    {
        if (target == null) return;
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Acid Ball";
        ball.transform.position = origin;
        ball.transform.localScale = Vector3.one * 0.22f;
        Collider collider = ball.GetComponent<Collider>();
        if (collider != null) { collider.enabled = false; Destroy(collider); }
        AcidProjectile projectile = ball.AddComponent<AcidProjectile>();
        projectile.origin = origin;
        projectile.target = target;
        projectile.damage = damage;
        EffectColors.Apply(ball, new Color(0.50f, 0.95f, 0.12f));
    }

    private void Update()
    {
        if (target == null || target.CurrentHealth <= 0f || GameManager.Instance == null || GameManager.Instance.IsGameOver)
        {
            Destroy(gameObject);
            return;
        }
        if (GameManager.Instance.WavePaused) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / TravelTime);
        Vector3 destination = target.transform.position + Vector3.up * 0.5f;
        transform.position = Vector3.Lerp(origin, destination, t) + Vector3.up * (4f * t * (1f - t));
        if (t < 1f) return;
        target.TakeDamage(target.Type == TowerType.Tank ? 50f : damage);
        Destroy(gameObject);
    }

}
