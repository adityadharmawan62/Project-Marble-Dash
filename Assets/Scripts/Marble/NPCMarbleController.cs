using UnityEngine;
using UnityEngine.AI;

public class NPCMarbleController : MarbleBase
{
    [Header("Target & Navigasi NPC")]
    public Transform finishLine;
    [SerializeField] private float repathInterval = 0.5f;

    [Header("Lompat NPC lewat NavMeshLink")]
    [SerializeField] private float npcJumpExtraHeight = 1f;
    [SerializeField] private float npcJumpTimeout = 3f;

    private NavMeshAgent agent;
    private float repathTimer;

    // State lompatan NPC
    private bool isJumpingLink;
    private float jumpTimer;
    private Vector3 jumpTarget;
    private float defaultLinearDamping;

    protected override void Awake()
    {
        base.Awake();
        agent = GetComponent<NavMeshAgent>();
        defaultLinearDamping = rb.linearDamping;
    }

    protected override void Start()
    {
        base.Start();
        InitializeNPC();
    }

    public void InitializeNPC()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.autoTraverseOffMeshLink = false;
        agent.baseOffset = 0f;
        agent.speed = maxSpeed * speedMultiplier;

        Vector3 groundCheckPos = transform.position - Vector3.up * ballRadius;
        if (NavMesh.SamplePosition(groundCheckPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            Debug.LogError($"[NPCMarbleController] Tidak ditemukan NavMesh di sekitar {groundCheckPos}!");
            return;
        }

        if (agent.isOnNavMesh && finishLine != null)
        {
            agent.SetDestination(finishLine.position);
        }
    }

    protected override void Update()
    {
        base.Update();

        if (transform.position.y < fallThreshold)
        {
            Respawn();
            return;
        }

        if (agent == null) return;

        if (isJumpingLink)
        {
            HandleLinkJump();
            return;
        }

        if (finishLine == null) return;

        Vector3 bottomOfBall = transform.position - Vector3.up * ballRadius;

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(bottomOfBall, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                agent.SetDestination(finishLine.position);
            }
            return;
        }

        agent.nextPosition = bottomOfBall;

        if (agent.isOnOffMeshLink)
        {
            StartLinkJump();
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            agent.SetDestination(finishLine.position);
            repathTimer = repathInterval;
        }

        if (!agent.pathPending)
        {
            if (agent.remainingDistance > 0.5f)
            {
                Vector3 dir = agent.steeringTarget - transform.position;
                dir.y = 0f;
                dir.Normalize();
                moveDir = new Vector2(dir.x, dir.z);
            }
            else
            {
                moveDir = Vector2.zero;
            }
        }
    }

    private void FixedUpdate()
    {
        if (IsFrozen) return;
        if (isJumpingLink) return;

        Vector3 finalMoveDirection = new Vector3(moveDir.x, 0f, moveDir.y).normalized;
        ApplyHorizontalMovement(finalMoveDirection);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Spike"))
        {
            Respawn();
        }
    }

    // --- LOMPATAN NAVMESH LINK ---
    private void StartLinkJump()
    {
        OffMeshLinkData link = agent.currentOffMeshLinkData;

        Vector3 start = transform.position;
        Vector3 end = link.endPos + Vector3.up * agent.baseOffset;
        jumpTarget = end;

        float g = Mathf.Max(-Physics.gravity.y, 0.01f);
        float apex = Mathf.Max(start.y, end.y) + npcJumpExtraHeight;

        float vy = Mathf.Sqrt(2f * g * (apex - start.y));
        float tUp = vy / g;
        float tDown = Mathf.Sqrt(2f * (apex - end.y) / g);
        float totalTime = tUp + tDown;

        Vector3 flat = end - start;
        flat.y = 0f;

        Vector3 velocity = flat / totalTime;
        velocity.y = vy;

        rb.linearDamping = 0f;
        rb.linearVelocity = velocity;

        isJumpingLink = true;
        jumpTimer = 0f;
    }

    private void HandleLinkJump()
    {
        jumpTimer += Time.deltaTime;

        Vector3 flatDelta = jumpTarget - transform.position;
        flatDelta.y = 0f;

        bool landedNearTarget = jumpTimer > 0.3f && IsGrounded() && flatDelta.magnitude < 1.5f;

        if (landedNearTarget || jumpTimer > npcJumpTimeout)
        {
            EndLinkJump();
        }
    }

    private void EndLinkJump()
    {
        isJumpingLink = false;
        rb.linearDamping = defaultLinearDamping;

        if (agent != null)
        {
            if (agent.isOnOffMeshLink) agent.CompleteOffMeshLink();
            agent.nextPosition = transform.position;
        }
    }

    protected override void Respawn()
    {
        if (isJumpingLink)
        {
            isJumpingLink = false;
            rb.linearDamping = defaultLinearDamping;
        }

        base.Respawn();

        if (agent != null)
        {
            agent.Warp(currentRespawnPosition);
            if (finishLine != null) agent.SetDestination(finishLine.position);
        }
    }
}