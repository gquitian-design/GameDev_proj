using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZombieBehavior1 : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform characterModel;
    [SerializeField] private Animator animator;

    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float catchDistance = 1.5f;

    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float lookAhead = 2f;
    [SerializeField] private float angleStep = 15f;
    [SerializeField] private int maxSteps = 12;
    [SerializeField] private float avoidanceDuration = 0.5f;

    private CharacterController controller;

    private bool hasCaughtPlayer = false;

    private float groundY;
    private float currentY = 0f;
    private float steerSide = 1f;

    private float avoidanceTimer = 0f;
    private Vector3 avoidanceDirection = Vector3.zero;

    private Quaternion initialModelRotation;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (controller == null)
        {
            Debug.LogError("Character Controller not found");
            enabled = false;
            return;
        }

        groundY = transform.position.y;

        //find player
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");

            if (p != null)
                player = p.transform;
        }

        //get animator
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
            animator.applyRootMotion = false;

        //save rotation
        if (characterModel != null)
        {
            initialModelRotation = characterModel.rotation;
        }
    }

    void Update()
    {
        if (player == null || hasCaughtPlayer)
        {
            SetMoving(false);
            return;
        }

        //dirtection
        Vector3 toPlayer = player.position - transform.position;

        toPlayer.y = 0f;

        float distance = toPlayer.magnitude;

        //if caught
        if (distance <= catchDistance && HasClearLineToPlayer())
        {
            hasCaughtPlayer = true;

            Debug.Log("Zombie has caught the player");

            SetMoving(false);
            return;
        }

        //move dir
        Vector3 desiredDirection = toPlayer.normalized;

        Vector3 moveDirection = GetSteerDirection(desiredDirection, distance);

        if (moveDirection.sqrMagnitude < 0.001f)
        {
            SetMoving(false);
            return;
        }

        MoveZombie(moveDirection);
        RotateZombie(moveDirection);
    }

    void MoveZombie(Vector3 direction)
    {
        Vector3 previousPosition = transform.position;

        Vector3 movement = direction * moveSpeed * Time.deltaTime;

        //lock y
        movement.y = groundY - transform.position.y;

        controller.Move(movement);

        Vector3 actualMovement = transform.position - previousPosition;

        actualMovement.y = 0f;

        SetMoving(actualMovement.sqrMagnitude > 0.000001f);
    }

    void RotateZombie(Vector3 direction)
    {
        if (characterModel == null)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float targetY = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        currentY = Mathf.LerpAngle(currentY, targetY, rotationSpeed * Time.deltaTime);

        characterModel.rotation = Quaternion.AngleAxis(currentY, Vector3.up) * initialModelRotation;
    }

    Vector3 GetSteerDirection(Vector3 desired, float distanceToPlayer)
    {
        float checkDistance = Mathf.Min(lookAhead, distanceToPlayer);

        avoidanceTimer -= Time.deltaTime;

        //contginue avoid
        if (avoidanceTimer > 0f && avoidanceDirection != Vector3.zero)
        {
            if (IsClear(avoidanceDirection, checkDistance))
            {
                return avoidanceDirection;
            }
        }

        //move toward player when possible
        if (IsClear(desired, checkDistance))
        {
            avoidanceDirection = Vector3.zero;
            return desired;
        }

        //check sides
        for (int i = 1; i <= maxSteps; i++)
        {
            float angle = i * angleStep;

            Vector3 first =
                Quaternion.Euler(0f, angle * steerSide, 0f) * desired;

            if (IsClear(first, checkDistance))
            {
                avoidanceDirection = first;
                avoidanceTimer = avoidanceDuration;

                return first;
            }

            Vector3 second =
                Quaternion.Euler(0f, -angle * steerSide, 0f) * desired;

            if (IsClear(second, checkDistance))
            {
                steerSide = -steerSide;

                avoidanceDirection = second;
                avoidanceTimer = avoidanceDuration;

                return second;
            }
        }

        // No clear direction found
        return Vector3.zero;
    }

    bool IsClear(Vector3 direction, float distance)
    {
        if (direction.sqrMagnitude < 0.001f)
            return false;

        direction.Normalize();

        float radius = controller.radius * 0.95f;

        float halfHeight = Mathf.Max(controller.height * 0.5f - radius, 0f);

        Vector3 center = transform.TransformPoint(controller.center);

        Vector3 bottom = center - Vector3.up * halfHeight;

        Vector3 top = center + Vector3.up * halfHeight;

        bool blocked = Physics.CapsuleCast(bottom, top, radius, direction, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);

        // Visualize obstacle detection
        Debug.DrawRay(center, direction * distance, blocked ? Color.red : Color.green);

        return !blocked;
    }

    bool HasClearLineToPlayer()
    {
        Vector3 origin = transform.TransformPoint(controller.center);

        Vector3 target = new Vector3(player.position.x, origin.y, player.position.z);

        return !Physics.Linecast(origin, target, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    void SetMoving(bool moving)
    {
        if (animator != null)
        {
            animator.SetFloat(
                "Speed",
                moving ? 1f : 0f
            );
        }
    }
}
