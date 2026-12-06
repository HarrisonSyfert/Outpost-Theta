using UnityEngine;

public enum EnemyDamageType { Standard, Heavy, Explosive, Railgun, Vehicle }

public class EnemyHealth : MonoBehaviour
{
    public float maxHealth = 20f;
    public int reward = 10;
    public float CurrentHealth { get; private set; }
    public int UnlockWave { get; private set; } = 1;
    public bool IsStealth { get; private set; }
    public bool HasHeavyWeakness { get; private set; }
    public bool IsBreachBeast { get; private set; }
    public bool IsBoss { get; private set; }
    public float HealthBarHeight { get; private set; } = 0.1f;
    public bool IsMarked => Time.time < markUntil;
    public bool CanBeTargeted => CurrentHealth > 0f && (!IsStealth || IsMarked);
    private float burnUntil;
    private float burnDamagePerSecond;
    private GameObject burnIndicator;
    private float markUntil;
    private GameObject markIndicator;

    private void Awake() => CurrentHealth = maxHealth;

    public void Configure(float health, int killReward, int unlockWave = 1, bool stealth = false, bool heavyWeakness = false, float healthBarHeight = 0.1f, bool breachBeast = false, bool boss = false)
    {
        maxHealth = health;
        reward = killReward;
        UnlockWave = unlockWave;
        IsStealth = stealth;
        HasHeavyWeakness = heavyWeakness;
        IsBreachBeast = breachBeast;
        IsBoss = boss;
        HealthBarHeight = healthBarHeight;
        CurrentHealth = maxHealth;
    }

    public static float DamageMultiplier(EnemyDamageType type, bool heavyWeakness, bool marked)
    {
        float weakness = !heavyWeakness ? 1f : type == EnemyDamageType.Heavy ? 2f : type == EnemyDamageType.Explosive ? 1.25f : 1f;
        return weakness * (marked ? 1.25f : 1f);
    }

    public void TakeDamage(float damage, EnemyDamageType type = EnemyDamageType.Standard)
    {
        if (!CanBeTargeted) return;
        bool vehicle = type == EnemyDamageType.Vehicle;
        EnemyDamageType modifierType = vehicle ? EnemyDamageType.Heavy : type == EnemyDamageType.Railgun ? (IsBreachBeast ? EnemyDamageType.Explosive : EnemyDamageType.Heavy) : type;
        float multiplier = IsBoss && !vehicle ? 0.85f * (IsMarked ? 1.25f : 1f) : DamageMultiplier(modifierType, HasHeavyWeakness, IsMarked);
        CurrentHealth -= damage * multiplier;
        if (CurrentHealth <= 0f)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.AddMoney(reward);
            Destroy(gameObject);
        }
    }

    public void ApplyMark(float duration)
    {
        markUntil = Time.time + duration;
        if (markIndicator != null) return;
        markIndicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
        markIndicator.name = "Tachyon Mark";
        markIndicator.transform.SetParent(transform, false);
        markIndicator.transform.localPosition = new Vector3(0.4f, HealthBarHeight - 0.15f, 0f);
        markIndicator.transform.localScale = Vector3.one * 0.25f;
        EffectColors.Apply(markIndicator, Color.cyan);
        Destroy(markIndicator.GetComponent<Collider>());
    }

    public void ApplyBurn(float damagePerSecond, float duration)
    {
        if (!CanBeTargeted) return;
        burnDamagePerSecond = Mathf.Max(burnDamagePerSecond, damagePerSecond);
        burnUntil = Time.time + duration;
        if (burnIndicator == null)
        {
            burnIndicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            burnIndicator.name = "Arc Damage Indicator";
            burnIndicator.transform.SetParent(transform, false);
            burnIndicator.transform.localPosition = new Vector3(0f, HealthBarHeight - 0.2f, 0f);
            burnIndicator.transform.localScale = new Vector3(0.32f, 0.5f, 0.32f);
            EffectColors.Apply(burnIndicator, new Color(0.15f, 0.8f, 1f));
            Destroy(burnIndicator.GetComponent<Collider>());
        }
    }

    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused)) return;
        if (Time.time >= markUntil && markIndicator != null) Destroy(markIndicator);
        if (Time.time < burnUntil)
            TakeDamage(burnDamagePerSecond * Mathf.Min(Time.deltaTime, burnUntil - (Time.time - Time.deltaTime)));
        else
        {
            burnDamagePerSecond = 0f;
            if (burnIndicator != null) Destroy(burnIndicator);
        }
    }

    private void OnGUI()
    {
        if (Camera.main == null || CurrentHealth <= 0f || CurrentHealth >= maxHealth) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * HealthBarHeight);
        if (screen.z <= 0f) return;

        const float width = 38f;
        const float height = 6f;
        float x = screen.x - width / 2f;
        float y = Screen.height - screen.y;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - 1f, y - 1f, width + 2f, height + 2f), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, CurrentHealth / maxHealth);
        GUI.DrawTexture(new Rect(x, y, width * Mathf.Clamp01(CurrentHealth / maxHealth), height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
