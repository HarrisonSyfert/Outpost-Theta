using System.Collections;
using UnityEngine;

public enum TowerType { Rifle, Sniper, Barricade, Grenade, BarbedWire, Flamethrower, Searchlight, MachineGun, Mortar, Medic, RecruitmentCenter, EngineeringStation, SupplyCenter, Airfield, Armory, Tank, ResearchLab }

public class Tower : MonoBehaviour
{
    public TowerType towerType = TowerType.Rifle;
    public float range = 4.5f;
    public float damage = 8f;
    public float shotsPerSecond = 1.5f;
    private float nextShot;
    private float spin;
    private float nextSupportSound;
    private RifleNestVisual rifleVisual;
    private SpecialistTowerVisual specialistVisual;
    private AutocannonAudio autocannonAudio;
    public bool HasArtilleryTarget { get; private set; }
    public Vector2Int ArtilleryTargetCell { get; private set; }
    public bool SetArtilleryTarget(Vector2Int cell, NewGridSystem grid)
    {
        if (towerType != TowerType.Mortar || grid == null || !grid.IsInBounds(cell)) return false;
        Vector3 delta = grid.CellToWorld(cell) - transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude > range * range) return false;
        ArtilleryTargetCell = cell;
        HasArtilleryTarget = true;
        return true;
    }

    public void Configure(TowerType type)
    {
        towerType = type;
        if (type == TowerType.Sniper)
        {
            gameObject.name = "Railgun Turret";
            range = 16f;
            damage = 120f;
            shotsPerSecond = 1f / 5f;
        }
        else if (type == TowerType.Grenade)
        {
            gameObject.name = "Plasma Grenade Launcher";
            range = 6f;
            damage = 25f;
            shotsPerSecond = 0.2f;
        }
        else if (type == TowerType.Armory)
        {
            gameObject.name = "Vehicle Foundry";
            gameObject.AddComponent<Armory>();
        }
        else if (type == TowerType.Airfield)
        {
            gameObject.name = "Launch Pad";
            gameObject.AddComponent<Airfield>();
        }
        else if (type == TowerType.ResearchLab)
        {
            gameObject.name = "Research Lab";
        }
        else if (type == TowerType.RecruitmentCenter || type == TowerType.EngineeringStation || type == TowerType.SupplyCenter)
        {
            gameObject.name = type == TowerType.RecruitmentCenter ? "Civil Enlistment" : type == TowerType.EngineeringStation ? "3D Fabrication" : "Requisition Hub";
        }
        else if (type == TowerType.Medic)
        {
            gameObject.name = "BioChemical Station";
            range = 5f;
        }
        else if (type == TowerType.Mortar)
        {
            gameObject.name = "Plasma Artillery";
            range = 14f;
            damage = 110f;
            shotsPerSecond = 1f / 7f;
        }
        else if (type == TowerType.MachineGun)
        {
            gameObject.name = "Autocannon";
            range = 5.5f;
            damage = 7f;
            shotsPerSecond = 7f;
            autocannonAudio = gameObject.AddComponent<AutocannonAudio>();
        }
        else if (type == TowerType.Searchlight)
        {
            gameObject.name = "Tachyon Sensor";
            range = 4f;
            shotsPerSecond = 4f;
        }
        else if (type == TowerType.Flamethrower)
        {
            gameObject.name = "Arc Emitter";
            range = 3.5f;
            damage = 3f;
            shotsPerSecond = 2f;
        }
        else
        {
            gameObject.name = "Laser Turret";
            range = 4.5f;
            damage = 8f;
            shotsPerSecond = 1.5f;
        }
        BuildVisual();
    }

    private void Update()
    {
        if (GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused))
            return;

        if (towerType == TowerType.RecruitmentCenter || towerType == TowerType.EngineeringStation || towerType == TowerType.SupplyCenter || towerType == TowerType.Airfield || towerType == TowerType.Armory || towerType == TowerType.ResearchLab)
            return;

        if (towerType == TowerType.Medic)
        {
            StructureHealth healingTarget = FindHealingTarget();
            if (healingTarget != null)
            {
                healingTarget.Repair(10f * GameManager.Instance.ResearchHealingMultiplier * Time.deltaTime);
                if (Time.time >= nextSupportSound)
                {
                    GameSoundEmitter.PlayOn(gameObject, "Healing Pulse");
                    nextSupportSound = Time.time + 2f;
                }
            }
            return;
        }

        if (towerType == TowerType.Searchlight)
        {
            if (Time.time < nextShot) return;
            nextShot = Time.time + 1f / shotsPerSecond;
            bool newDetection = false;
            foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            {
                Vector3 offset = enemy.transform.position - transform.position;
                offset.y = 0f;
                if (enemy.IsStealth && offset.sqrMagnitude <= range * range && enemy.CurrentHealth > 0f)
                {
                    newDetection |= !enemy.IsMarked;
                    enemy.ApplyMark(10f);
                }
            }
            if (newDetection && Time.time >= nextSupportSound)
            {
                GameSoundEmitter.PlayOn(gameObject, "Sensor Ping");
                nextSupportSound = Time.time + 2f;
            }
            return;
        }

        if (towerType == TowerType.Mortar)
        {
            if (!GameManager.Instance.WaveActive || !HasArtilleryTarget || Time.time < nextShot) return;
            NewGridSystem grid = FindFirstObjectByType<NewGridSystem>();
            if (grid == null || !grid.IsInBounds(ArtilleryTargetCell)) return;
            Vector3 impact = grid.TargetCellToWorld(ArtilleryTargetCell);
            if (specialistVisual != null) specialistVisual.AimAt(impact);
            nextShot = Time.time + 1f / (shotsPerSecond * GameManager.Instance.ResearchFireRateMultiplier);
            GameSoundEmitter.PlayOn(gameObject, "Artillery Launch");
            GrenadeProjectile.Launch(specialistVisual != null ? specialistVisual.MuzzlePosition : transform.position + Vector3.up, impact, damage * GameManager.Instance.ResearchDamageMultiplier, 4f, 2f, true, respectTargetHeight: true);
            return;
        }
        EnemyHealth target = FindTarget();
        if (towerType == TowerType.MachineGun)
        {
            spin = Mathf.MoveTowards(spin, target != null ? 1f : 0f, Time.deltaTime / (target != null ? 3f : 1f));
            if (autocannonAudio != null) autocannonAudio.SetSpin(spin);
        }
        if (target == null)
            return;
        if (Time.time < nextShot) return;

        if (specialistVisual != null) specialistVisual.AimAt(target.transform.position);

        nextShot = Time.time + 1f / ((towerType == TowerType.MachineGun ? Mathf.Lerp(1f, shotsPerSecond, spin) : shotsPerSecond) * GameManager.Instance.ResearchFireRateMultiplier);
        float researchedDamage = damage * GameManager.Instance.ResearchDamageMultiplier;
        string sound = towerType == TowerType.Rifle ? "Laser Shot" : towerType == TowerType.Sniper ? "Railgun Shot" :
            towerType == TowerType.Grenade ? "Plasma Launch" : towerType == TowerType.Mortar ? "Artillery Launch" :
            towerType == TowerType.Flamethrower ? "Arc Burst" : null;
        if (sound != null) GameSoundEmitter.PlayOn(gameObject, sound);
        if (towerType == TowerType.Grenade)
            GrenadeProjectile.Launch(specialistVisual != null ? specialistVisual.MuzzlePosition : transform.position + Vector3.up, target.transform.position, researchedDamage, 3f, 1f, true);
        else if (towerType == TowerType.Mortar)
            GrenadeProjectile.Launch(specialistVisual != null ? specialistVisual.MuzzlePosition : transform.position + Vector3.up, target.transform.position, researchedDamage, 4f, 2f, true);
        else if (towerType == TowerType.Flamethrower)
            FireArc(target);
        else
        {
            Vector3 targetPosition = target.transform.position + Vector3.down * 0.5f;
            if (rifleVisual != null) rifleVisual.AimAt(targetPosition);
            if (autocannonAudio != null) autocannonAudio.PlayShot();
            target.TakeDamage(researchedDamage, towerType == TowerType.Sniper ? EnemyDamageType.Railgun : EnemyDamageType.Standard);
            StartCoroutine(ShowTracer(targetPosition));
        }
    }

    private void FireArc(EnemyHealth target)
    {
        Vector3 direction = target.transform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        direction.Normalize();
        transform.rotation = Quaternion.LookRotation(direction);
        if (specialistVisual != null) specialistVisual.AimAt(target.transform.position);

        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (!enemy.CanBeTargeted) continue;
            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > range * range || Vector3.Angle(direction, offset) > 35f) continue;
            enemy.TakeDamage(damage * GameManager.Instance.ResearchDamageMultiplier);
            if (enemy.CurrentHealth > 0f) enemy.ApplyBurn(3f * GameManager.Instance.ResearchDamageMultiplier, 3f);
        }
        StartCoroutine(ShowArc(direction));
    }

    private IEnumerator ShowArc(Vector3 direction)
    {
        GameObject effect = new GameObject("Arc Discharge");
        Vector3 origin = specialistVisual != null ? specialistVisual.MuzzlePosition : transform.position + Vector3.up * 0.6f;
        for (int arc = -1; arc <= 1; arc++)
        {
            GameObject strand = new GameObject("Arc Strand");
            strand.transform.SetParent(effect.transform, false);
            LineRenderer line = strand.AddComponent<LineRenderer>();
            line.positionCount = 6;
            Vector3 end = origin + Quaternion.Euler(0f, arc * 22f, 0f) * direction * range;
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = i / (float)(line.positionCount - 1);
                Vector3 jitter = i == 0 || i == line.positionCount - 1 ? Vector3.zero : Random.insideUnitSphere * 0.15f;
                line.SetPosition(i, Vector3.Lerp(origin, end, t) + jitter);
            }
            line.startWidth = 0.06f;
            line.endWidth = 0.025f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = Color.white;
            line.endColor = Color.cyan;
        }
        yield return new WaitForSeconds(0.15f);
        foreach (LineRenderer line in effect.GetComponentsInChildren<LineRenderer>()) Destroy(line.material);
        Destroy(effect);
    }

    private StructureHealth FindHealingTarget()
    {
        StructureHealth best = null;
        float bestHealth = float.MaxValue;
        float bestDistance = float.MaxValue;
        foreach (StructureHealth structure in FindObjectsByType<StructureHealth>(FindObjectsSortMode.None))
        {
            if (structure == null || structure.gameObject == gameObject || structure.Type == TowerType.Tank ||
                !structure.Repairable || structure.CurrentHealth <= 0f || structure.CurrentHealth >= structure.MaxHealth) continue;
            Vector3 offset = structure.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance > range * range) continue;
            if (structure.CurrentHealth < bestHealth || (Mathf.Approximately(structure.CurrentHealth, bestHealth) && distance < bestDistance))
            {
                best = structure;
                bestHealth = structure.CurrentHealth;
                bestDistance = distance;
            }
        }
        return best;
    }

    private EnemyHealth FindTarget()
    {
        EnemyHealth best = null;
        float bestDistance = float.MaxValue;
        NewGridSystem targetGrid = towerType == TowerType.MachineGun ? FindFirstObjectByType<NewGridSystem>() : null;
        int bestProgress = int.MaxValue;
        foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (!enemy.CanBeTargeted) continue;
            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (towerType == TowerType.Mortar && distance < 3f * 3f) continue;
            int progress = int.MaxValue;
            if (targetGrid != null && targetGrid.flowField != null)
            {
                Vector2Int cell = targetGrid.WorldCell(enemy.transform.position);
                if (targetGrid.IsInBounds(cell) && targetGrid.flowField.IsReachable(cell)) progress = targetGrid.flowField.GetDistance(cell);
            }
            bool betterTarget = towerType == TowerType.MachineGun
                ? best == null || progress < bestProgress || (progress == bestProgress && distance < bestDistance)
                : towerType == TowerType.Sniper
                ? best == null || enemy.UnlockWave > best.UnlockWave ||
                  (enemy.UnlockWave == best.UnlockWave && (enemy.CurrentHealth > best.CurrentHealth ||
                   (Mathf.Approximately(enemy.CurrentHealth, best.CurrentHealth) && distance < bestDistance)))
                : towerType == TowerType.Rifle
                    ? best == null || enemy.UnlockWave < best.UnlockWave ||
                      (enemy.UnlockWave == best.UnlockWave && distance < bestDistance)
                    : distance < bestDistance;
            if (distance <= range * range && betterTarget)
            {
                best = enemy;
                bestDistance = distance;
                bestProgress = progress;
            }
        }
        return best;
    }

    private void BuildVisual()
    {
        if (towerType == TowerType.Rifle)
        {
            rifleVisual = gameObject.AddComponent<RifleNestVisual>();
            return;
        }
        if (towerType == TowerType.Sniper || towerType == TowerType.MachineGun || towerType == TowerType.Flamethrower || towerType == TowerType.Grenade || towerType == TowerType.Mortar)
        {
            specialistVisual = gameObject.AddComponent<SpecialistTowerVisual>();
            specialistVisual.Build(towerType);
            return;
        }
        Renderer baseRenderer = GetComponent<Renderer>();
        if (towerType == TowerType.Searchlight || towerType == TowerType.Medic || towerType == TowerType.RecruitmentCenter || towerType == TowerType.EngineeringStation || towerType == TowerType.SupplyCenter || towerType == TowerType.ResearchLab)
        {
            gameObject.AddComponent<SupportBuildingVisual>().Build(towerType);
            return;
        }
        if (towerType == TowerType.Airfield)
        {
            gameObject.AddComponent<AirfieldVisual>().BuildRunway();
            return;
        }
        if (towerType == TowerType.Armory)
        {
            gameObject.AddComponent<ArmoryTankVisual>().BuildArmory();
            return;
        }
        if (towerType == TowerType.RecruitmentCenter || towerType == TowerType.EngineeringStation || towerType == TowerType.SupplyCenter)
        {
            if (baseRenderer != null)
                baseRenderer.material.color = towerType == TowerType.RecruitmentCenter ? new Color(0.2f, 0.5f, 0.8f) : towerType == TowerType.EngineeringStation ? new Color(0.8f, 0.55f, 0.15f) : new Color(0.3f, 0.65f, 0.3f);
            return;
        }
        if (baseRenderer != null)
            baseRenderer.material.color = towerType == TowerType.Mortar ? new Color(0.3f, 0.3f, 0.35f) : towerType == TowerType.MachineGun ? new Color(0.2f, 0.25f, 0.18f) : towerType == TowerType.Searchlight ? new Color(0.85f, 0.8f, 0.35f) : towerType == TowerType.Flamethrower ? new Color(0.65f, 0.18f, 0.08f) : towerType == TowerType.Grenade ? new Color(0.45f, 0.3f, 0.12f) : towerType == TowerType.Sniper
                ? new Color(0.18f, 0.32f, 0.52f)
                : new Color(0.38f, 0.34f, 0.24f);

        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrel.name = "Gun Barrel";
        barrel.transform.SetParent(transform);
        barrel.transform.localPosition = new Vector3(0f, 0.55f, towerType == TowerType.Sniper ? 0.75f : 0.45f);
        barrel.transform.localScale = new Vector3(0.14f, 0.14f, towerType == TowerType.Sniper ? 1.5f : 0.85f);
        if (towerType == TowerType.Mortar)
        {
            barrel.transform.localPosition = new Vector3(0f, 0.65f, 0.15f);
            barrel.transform.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
        }
        barrel.GetComponent<Renderer>().material.color = Color.black;
        Destroy(barrel.GetComponent<Collider>());
    }

    private IEnumerator ShowTracer(Vector3 target)
    {
        GameObject tracer = new GameObject("Shot Tracer");
        LineRenderer line = tracer.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.SetPosition(0, rifleVisual != null ? rifleVisual.MuzzlePosition : specialistVisual != null ? specialistVisual.MuzzlePosition : transform.position + Vector3.up * 0.65f);
        line.SetPosition(1, target);
        line.startWidth = 0.045f;
        line.endWidth = 0.018f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = towerType == TowerType.Sniper ? new Color(0.7f, 0.3f, 1f) : towerType == TowerType.Rifle ? Color.cyan : Color.yellow;
        line.endColor = Color.white;
        yield return new WaitForSeconds(0.07f);
        Destroy(tracer);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.75f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, range);
        if (towerType == TowerType.Mortar)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 3f);
        }
    }
}
