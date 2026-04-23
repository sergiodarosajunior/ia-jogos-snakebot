using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "AIBehaviours/SmartBot")]
public class SmartBot : AIBehaviour
{
    // Raios de percepção
    private float orbDetectionRadius = 15f;
    private float dangerRadius = 5f;
    private float wanderTimer = 0f;
    private float wanderInterval = 2f;

    // Estado atual do bot
    private enum BotState { Wander, SeekOrb, Flee }
    private BotState currentState = BotState.Wander;

    // Referências em runtime
    private GameLogic gameLogic;
    private GameObject nearestOrb;
    private GameObject nearestDanger;

    public override void Init(GameObject own, SnakeMovement ownMove)
    {
        base.Init(own, ownMove);
        gameLogic = Object.FindFirstObjectByType<GameLogic>();
        GenerateRandomWanderPoint();
    }

    public override void Execute()
    {
        if (owner == null || ownerMovement.isDead) return;

        // === PERCEBER ===
        nearestOrb = FindNearestOrb();
        nearestDanger = FindNearestDanger();

        // === DECIDIR ===
        currentState = DecideState();

        // === AGIR ===
        switch (currentState)
        {
            case BotState.Flee:
                ExecuteFlee();
                break;
            case BotState.SeekOrb:
                ExecuteSeekOrb();
                break;
            case BotState.Wander:
                ExecuteWander();
                break;
        }
    }

    // ==========================================
    // PERCEPÇÃO
    // ==========================================

    GameObject FindNearestOrb()
    {
        if (gameLogic == null) return null;

        GameObject closest = null;
        float closestDist = orbDetectionRadius;

        for (int i = 0; i < gameLogic.orbPool.Count; i++)
        {
            GameObject orb = gameLogic.orbPool[i];
            if (orb == null || !orb.activeInHierarchy) continue;

            float dist = Vector2.Distance(owner.transform.position, orb.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = orb;
            }
        }
        return closest;
    }

    GameObject FindNearestDanger()
    {
        if (gameLogic == null) return null;

        GameObject closest = null;
        float closestDist = dangerRadius;

        for (int i = 0; i < gameLogic.snakes.Count; i++)
        {
            GameObject snake = gameLogic.snakes[i];
            if (snake == null) continue;

            SnakeMovement sm = snake.GetComponentInChildren<SnakeMovement>();
            if (sm == null || sm.isDead) continue;
            if (sm.gameObject == owner) continue; // ignora a si mesmo

            // Verifica distância da cabeça inimiga
            float dist = Vector2.Distance(owner.transform.position, sm.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = sm.gameObject;
            }

            // Verifica distância de cada segmento do corpo inimigo
            for (int j = 0; j < sm.bodyParts.Count; j++)
            {
                if (sm.bodyParts[j] == null) continue;
                float bodyDist = Vector2.Distance(owner.transform.position, sm.bodyParts[j].position);
                if (bodyDist < closestDist)
                {
                    closestDist = bodyDist;
                    closest = sm.bodyParts[j].gameObject;
                }
            }
        }
        return closest;
    }

    // ==========================================
    // DECISÃO (Máquina de Estados)
    // ==========================================

    BotState DecideState()
    {
        // Prioridade 1: Fugir se há perigo próximo
        if (nearestDanger != null)
        {
            float dangerDist = Vector2.Distance(owner.transform.position, nearestDanger.transform.position);
            if (dangerDist < dangerRadius)
                return BotState.Flee;
        }

        // Prioridade 2: Buscar orbe se há um por perto
        if (nearestOrb != null)
            return BotState.SeekOrb;

        // Padrão: Vaguear
        return BotState.Wander;
    }

    // ==========================================
    // AÇÃO
    // ==========================================

    void ExecuteFlee()
    {
        if (nearestDanger == null) return;

        // Calcula direção oposta ao perigo
        Vector3 fleeDir = owner.transform.position - nearestDanger.transform.position;
        fleeDir.z = 0f;
        fleeDir.Normalize();

        Vector3 fleeTarget = owner.transform.position + fleeDir * 10f;
        MoveTowards(fleeTarget);
    }

    void ExecuteSeekOrb()
    {
        if (nearestOrb == null || !nearestOrb.activeInHierarchy)
        {
            currentState = BotState.Wander;
            ExecuteWander();
            return;
        }

        MoveTowards(nearestOrb.transform.position);
    }

    void ExecuteWander()
    {
        wanderTimer += Time.deltaTime;

        // Chegou perto do ponto ou passou o tempo: gera novo ponto
        float distToTarget = Vector2.Distance(owner.transform.position, randomPoint);
        if (distToTarget < 1f || wanderTimer > wanderInterval)
        {
            GenerateRandomWanderPoint();
            wanderTimer = 0f;
        }

        MoveTowards(randomPoint);
    }

    // ==========================================
    // MOVIMENTO
    // ==========================================

    void MoveTowards(Vector3 targetPos)
    {
        direction = targetPos - owner.transform.position;
        direction.z = 0f;

        // Rotaciona suavemente na direção do alvo
        float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.AngleAxis(-angle, Vector3.forward);
        owner.transform.rotation = Quaternion.Slerp(
            owner.transform.rotation, rotation, ownerMovement.speed * Time.deltaTime
        );

        // Move na direção do alvo
        owner.transform.position = Vector2.MoveTowards(
            owner.transform.position, targetPos, ownerMovement.speed * Time.deltaTime
        );
    }

    void GenerateRandomWanderPoint()
    {
        randomPoint = new Vector3(
            Random.Range(owner.transform.position.x - 10f, owner.transform.position.x + 10f),
            Random.Range(owner.transform.position.y - 10f, owner.transform.position.y + 10f),
            0f
        );
    }
}
