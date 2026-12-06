using System;
using UnityEngine;

public class EnemyAi : MonoBehaviour
{
    public float MaxSpeed = 5;
    public float protectiveRadius = .2f;
    public float rotationSpeed = 5f;
    public float structureDamage = 20f;
    public float attacksPerSecond = 1f;
    public float headquartersAttackRange = 1.1f;
    public bool targetsTowers;
    private StructureHealth pursuitTarget;
    private Vector2Int pursuitCell = new Vector2Int(int.MinValue, int.MinValue);
    private Vector2Int pursuitStep;
    private int pursuitRevision = -1;
    private float nextPursuitSearch;
    private float nextAttack;

    private UnityEngine.Vector3 CurrentPosition;

    public NewGridSystem gridSystem; 
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (gridSystem == null || gridSystem.flowField == null || GameManager.Instance == null || (GameManager.Instance.IsGameOver || GameManager.Instance.WavePaused))
            return;

        Vector2Int cell = gridSystem.WorldCell(transform.position);
        if (targetsTowers && gridSystem.IsInBounds(cell) && PursueClosestTower(cell)) return;
        if (gridSystem.IsInBounds(cell) && !gridSystem.flowField.IsReachable(cell))
        {
            StructureHealth blocker = gridSystem.FindBlockingStructure(cell, out Vector2Int approach, targetsTowers);
            if (blocker == null) return;
            if (approach == cell)
            {
                if (Time.time >= nextAttack)
                {
                    blocker.TakeDamage(structureDamage);
                    nextAttack = Time.time + 1f / Mathf.Max(0.01f, attacksPerSecond);
                }
                return;
            }
            Vector3 destination = gridSystem.CellToWorld(approach);
            destination.y = transform.position.y;
            transform.position = Vector3.MoveTowards(transform.position, destination, MaxSpeed * BarbedWire.SpeedMultiplierAt(transform.position) * Time.deltaTime);
            return;
        }

        Vector3 towardHeadquarters = gridSystem.CellToWorld(gridSystem.goalCell) - transform.position;
        towardHeadquarters.y = 0f;
        if (towardHeadquarters.sqrMagnitude <= headquartersAttackRange * headquartersAttackRange)
        {
            if (towardHeadquarters.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(towardHeadquarters), rotationSpeed * Time.deltaTime);
            if (Time.time >= nextAttack)
            {
                GameManager.Instance.DamageHeadquarters(structureDamage);
                nextAttack = Time.time + 1f / Mathf.Max(0.01f, attacksPerSecond);
            }
            return;
        }

        Vector3 go = ConverPosition();
        if (go == Vector3.zero)
            return;
        float targetspeed = MaxSpeed * BarbedWire.SpeedMultiplierAt(transform.position);
        Vector3 Velocity = go.normalized * targetspeed;

        Quaternion targetRotation = Quaternion.LookRotation(Velocity.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        transform.position += Velocity * Time.deltaTime;
    }

    private bool PursueClosestTower(Vector2Int cell)
    {
        if (cell != pursuitCell || pursuitRevision != gridSystem.StructureRevision || Time.time >= nextPursuitSearch || (pursuitTarget != null && pursuitTarget.CurrentHealth <= 0f))
        {
            pursuitCell = cell;
            pursuitRevision = gridSystem.StructureRevision;
            nextPursuitSearch = Time.time + 0.5f;
            StructureHealth tower = gridSystem.FindClosestTower(cell);
            pursuitTarget = null;
            pursuitStep = cell;
            if (tower != null)
            {
                pursuitTarget = gridSystem.FindStructureApproach(cell, tower, false, out pursuitStep);
                if (pursuitTarget == null)
                    pursuitTarget = gridSystem.FindStructureApproach(cell, null, true, out pursuitStep);
                if (pursuitTarget == null)
                    pursuitTarget = gridSystem.FindBlockingStructure(cell, out pursuitStep, true);
            }
        }
        if (pursuitTarget == null || pursuitTarget.CurrentHealth <= 0f) return false;
        Vector3 destination = pursuitStep == cell ? pursuitTarget.transform.position : gridSystem.CellToWorld(pursuitStep);
        destination.y = transform.position.y;
        Vector3 direction = destination - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
        if (pursuitStep == cell)
        {
            if (Time.time >= nextAttack)
            {
                pursuitTarget.TakeDamage(structureDamage);
                nextAttack = Time.time + 1f / Mathf.Max(0.01f, attacksPerSecond);
            }
        }
        else
            transform.position = Vector3.MoveTowards(transform.position, destination, MaxSpeed * BarbedWire.SpeedMultiplierAt(transform.position) * Time.deltaTime);
        return true;
    }

    private Vector3 ConverPosition()
    {
        CurrentPosition = transform.position;
        
        //Take Each Position
        float xpos = CurrentPosition.x;
        float zpos = CurrentPosition.z;
        
        //Cast it to an int so we get the initial number (Ie: 5.77 -> 5)
        int ixpos = Mathf.RoundToInt(xpos / gridSystem.gridSize);
        int izpos = Mathf.RoundToInt(zpos / gridSystem.gridSize);

        //Get the Vector2Int direction from the flowfield by using a new Vector2Int based on our pos
        Vector2Int cell = new Vector2Int(ixpos, izpos);
        if (!gridSystem.IsInBounds(cell))
            return Vector3.zero;

        Vector2Int flowdir = gridSystem.flowField.GetDirection(cell);
        Vector3 direction = new Vector3(flowdir.x , 0, flowdir.y);

        return direction;
    }
}
