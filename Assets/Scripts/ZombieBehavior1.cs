using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ZombieBehavior1 : MonoBehaviour
{

    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float catchDistance = 1.5f;
    [SerializeField] private float rotationSpeed = 5f;

    //obstacle avoidance
     [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float lookAhead = 2f;      // how far ahead to check
    [SerializeField] private float probeRadius = 0.4f;  // about the zombie's radius
    [SerializeField] private float probeHeight = 0.5f;  // height of the rays off the ground
    [SerializeField] private float angleStep = 30f;
    [SerializeField] private int maxSteps = 6;          // 6 x 30 = up to 180 degrees

    private bool hasCaughtPlayer = false;
    private CharacterController controller;
    private float groundY;
    private float steerSide = 1f; //dodeg direction
    // Start is called before the first frame update
    void Start()
    {
        controller = GetComponent<CharacterController>();
        groundY = transform.position.y;

        if (player == null || player == transform)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            else Debug.LogError("No object tagged 'Player' found");
        }

        if (controller == null) Debug.LogError("Controller not found");
        else if (!controller.enabled) Debug.LogError("Controller is disabled");

        if (animator == null) animator = GetComponentInChildren<Animator>();
        foreach (Animator a in GetComponentsInChildren<Animator>())
        {
            if (a != animator) a.enabled = false;
        }

        if (Terrain.activeTerrain != null)
        {
            float terrainY = Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y;
            groundY = terrainY;
            if (!Mathf.Approximately(transform.position.y, groundY))
            {
                if (controller != null) controller.enabled = false;
                Vector3 pos = transform.position;
                pos.y = groundY;
                transform.position = pos;
                if (controller != null) controller.enabled = true;
            }
        }

        if (obstacleMask == 0)
        {
            int mask = LayerMask.GetMask("Obstacle");
            if (mask != 0) obstacleMask = mask;
        }

        EnsureObstacleColliders();
    }

    // Update is called once per frame
    void Update()
    {

        if(player == null)
        {
            return;
        }

        if (hasCaughtPlayer)
        {
            SetMoving(false);
            return;
        }


        //direction from zombie to player
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;


        //check if caught player
        if(distance <= catchDistance)
        {
            hasCaughtPlayer = true;
            Debug.Log("Zombie has caught the player");
            SetMoving(false);
            initializedSceneHandle = -1;
            SceneManager.LoadScene("MainMenu");
            return;
        }

        //move toward player
        Vector3 desired = toPlayer.normalized;
        Vector3 moveDirection = GetSteerDirection(desired, distance);

        if(moveDirection == Vector3.zero)
        {
            SetMoving(false);
            return;
        }

        Vector3 move = moveDirection * moveSpeed * Time.deltaTime;
        float targetY = Terrain.activeTerrain != null
            ? Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y
            : groundY;
        move.y = targetY - transform.position.y;
        controller.Move(move);
        SetMoving(true);

        //zombie rotation
        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    Vector3 GetSteerDirection(Vector3 desired, float distanceToPlayer)
    {
        float checkDist = Mathf.Min(lookAhead, distanceToPlayer);

        if(IsClear(desired, checkDist))
        {
            return desired;
        }

        for (int i = 1; i <= maxSteps; i++)
        {
            float angle = i * angleStep;

            Vector3 first = Quaternion.Euler(0f, angle * steerSide, 0f) * desired;
            if(IsClear(first, checkDist))
            {
                return first;
            }

            Vector3 second = Quaternion.Euler(0f, -angle * steerSide, 0f) * desired;
            if(IsClear(second, checkDist))
            {
                steerSide = -steerSide; //switches side to pass around
                return second;
            }
        }
        return Vector3.zero;
    }

    //make sure path is clear using sphere cast
    bool IsClear(Vector3 direction, float distance)
    {
        Vector3 origin = transform.position + Vector3.up * probeHeight;

        return !Physics.SphereCast(origin, probeRadius, direction, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }


    void SetMoving(bool moving)
    {
        if (animator != null)
        {
            animator.SetFloat("Speed", moving ? 1f : 0f);
        }
    }

    private static int initializedSceneHandle = -1;

    static void EnsureObstacleColliders()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (initializedSceneHandle == activeScene.handle) return;
        initializedSceneHandle = activeScene.handle;

        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        if (obstacleLayer < 0) return;

        foreach (MeshFilter mf in FindObjectsOfType<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.GetComponentInParent<Collider>() != null) continue;
            if (!IsObstacleHierarchy(mf.transform, obstacleLayer)) continue;

            mf.gameObject.layer = obstacleLayer;
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }
    }

    static bool IsObstacleHierarchy(Transform t, int obstacleLayer)
    {
        while (t != null)
        {
            if (t.gameObject.layer == obstacleLayer || t.CompareTag("obstacle")) return true;
            t = t.parent;
        }
        return false;
    }
}
