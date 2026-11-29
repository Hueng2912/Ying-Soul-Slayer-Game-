using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CharacterController))]
public class EnemyWander : MonoBehaviour
{
    [Header("Roaming and Chase")]
    public Transform roamCenter;
    public float roamRadius = 12f;
    public float moveSpeed = 1.8f;
    public float turnSpeed = 8f;
    [Tooltip("Enemy roams randomly outside this distance and chases the Player inside it.")]
    public float chaseRange = 12f;
    public float attackStopDistance = 1.4f;
    public Vector2 waitTimeRange = new Vector2(1f, 3f);

    [Header("Grounding")]
    public float groundSnapDistance = 8f;
    public float edgeCheckDistance = 0.5f;
    public float groundCheckDistance = 20f;
    public LayerMask groundLayers = ~0;

    private CharacterController controller;
    private Transform playerTarget;
    private Vector3 roamOrigin;
    private Vector3 destination;
    private float waitTimer;
    private bool hasDestination;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        // This enemy uses CharacterController movement. An old NavMeshAgent
        // on the scene object would otherwise move the same Transform too.
        NavMeshAgent oldAgent = GetComponent<NavMeshAgent>();
        if (oldAgent != null)
            oldAgent.enabled = false;

        CapsuleCollider extraCapsule = GetComponent<CapsuleCollider>();
        if (extraCapsule != null)
            extraCapsule.enabled = false;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTarget = player.transform;

        roamOrigin = roamCenter != null ? roamCenter.position : transform.position;
    }

    void Start()
    {
        // Use real colliders as ground. NavMesh sampling can snap an enemy to a
        // nearby roof or distant polygon when the city NavMesh is incomplete.
        if (TryFindColliderGround(out RaycastHit groundHit))
        {
            PlaceFeetOnSurface(groundHit.point);
        }
        else
        {
            Debug.LogWarning(
                "EnemyWander: No ground found beneath the Enemy. Check the road/city Mesh Colliders.",
                this
            );
        }

        roamOrigin = roamCenter != null ? roamCenter.position : transform.position;
    }

    void Update()
    {
        if (controller == null || !controller.enabled || !controller.isGrounded)
            return;

        if (playerTarget != null && TryChasePlayer())
            return;

        if (!hasDestination)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                ChooseDestination();
            return;
        }

        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.25f)
        {
            hasDestination = false;
            waitTimer = Random.Range(waitTimeRange.x, waitTimeRange.y);
            return;
        }

        MoveAlongGround(direction.normalized);
    }

    void PlaceFeetOnSurface(Vector3 surfacePoint)
    {
        float scaleY = transform.lossyScale.y;
        float rootOffset = controller.height * scaleY * 0.5f - controller.center.y * scaleY;
        controller.enabled = false;
        transform.position = surfacePoint + Vector3.up * (rootOffset + controller.skinWidth);
        controller.enabled = true;
    }

    bool TryFindColliderGround(out RaycastHit nearestHit)
    {
        nearestHit = default;
        float snapDistance = groundSnapDistance * Mathf.Max(1f, transform.lossyScale.y);
        Vector3 origin = transform.position + Vector3.up * snapDistance;
        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            snapDistance * 2f,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestVerticalDifference = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;

            // Ignore walls and vertical faces; we only want a walkable floor.
            if (Vector3.Dot(hit.normal, Vector3.up) < 0.5f)
                continue;

            float verticalDifference = Mathf.Abs(hit.point.y - transform.position.y);
            if (verticalDifference < nearestVerticalDifference)
            {
                nearestVerticalDifference = verticalDifference;
                nearestHit = hit;
            }
        }

        return nearestVerticalDifference < float.MaxValue;
    }

    bool TryChasePlayer()
    {
        Vector3 toPlayer = playerTarget.position - transform.position;
        Vector3 direction = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float distance = direction.magnitude;

        if (distance > chaseRange)
            return false;

        hasDestination = false;
        if (distance <= attackStopDistance)
            return true;

        if (!MoveAlongGround(direction.normalized))
        {
            // If a wall blocks the direct route, go back to roaming briefly
            // instead of continually pushing into it.
            waitTimer = 0.3f;
            return false;
        }

        return true;
    }

    bool MoveAlongGround(Vector3 direction)
    {
        if (!HasGroundAhead(direction))
        {
            hasDestination = false;
            waitTimer = 0.2f;
            return false;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );

        CollisionFlags flags = controller.Move(direction * moveSpeed * Time.deltaTime);
        if ((flags & CollisionFlags.Sides) != 0)
        {
            hasDestination = false;
            waitTimer = 0.25f;
            return false;
        }

        return true;
    }

    bool HasGroundAhead(Vector3 direction)
    {
        Bounds bounds = controller.bounds;
        Vector3 origin = new Vector3(
            transform.position.x,
            bounds.max.y + 0.1f,
            transform.position.z
        ) + direction * (controller.radius + edgeCheckDistance);

        return Physics.Raycast(
            origin,
            Vector3.down,
            groundCheckDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    void ChooseDestination()
    {
        Vector3 center = roamCenter != null ? roamCenter.position : roamOrigin;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * roamRadius;
            Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);
            Vector3 direction = candidate - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.25f && HasGroundAhead(direction.normalized))
            {
                destination = candidate;
                hasDestination = true;
                return;
            }
        }

        waitTimer = 1f;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Mathf.Abs(hit.normal.y) < 0.5f)
        {
            hasDestination = false;
            waitTimer = 0.25f;
        }
    }
}
