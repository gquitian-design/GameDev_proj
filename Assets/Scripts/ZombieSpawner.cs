using UnityEngine;

public class ZombieSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject zombiePrefab;
    public Transform player;

    [Header("Spawn Timing")]
    public float startInterval = 8f;     // seconds between spawns at the start
    public float minInterval = 1.5f;     // fastest it will ever get
    public float intervalDecay = 0.97f;  // multiplied after each spawn (lower = ramps up faster)

    [Header("Limits")]
    public int maxZombies = 30;

    [Header("Spawn Area")]
    public float minDistanceFromPlayer = 4.5f;
    public float maxDistanceFromPlayer = 20f;
    public Vector2 mapMin = new Vector2(6.2f, 22f);      // X/Z corner inside the fence
    public Vector2 mapMax = new Vector2(18.1f, 35.8f);   // opposite corner inside the fence
    public LayerMask groundMask = ~(1 << 6);

    float currentInterval;
    float timer;
    int alive;

    void Start()
    {
        currentInterval = startInterval;
        timer = currentInterval;

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            else Debug.LogError("ZombieSpawner: No object tagged 'Player' found");
        }
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = currentInterval;
        currentInterval = Mathf.Max(minInterval, currentInterval * intervalDecay);

        if (alive < maxZombies)
            TrySpawn();
    }

    void TrySpawn()
    {
        if (zombiePrefab == null || player == null) return;

        int obstacleMask = LayerMask.GetMask("Obstacle");
        Terrain terrain = Terrain.activeTerrain;

        for (int i = 0; i < 30; i++) // attempts to find a valid spot
        {
            Vector3 pos = new Vector3(
                Random.Range(mapMin.x, mapMax.x), 200f,
                Random.Range(mapMin.y, mapMax.y));

            Vector3 spawnPos;
            if (Physics.Raycast(pos, Vector3.down, out RaycastHit hit, 500f, groundMask, QueryTriggerInteraction.Ignore))
            {
                spawnPos = hit.point;
                if (terrain != null)
                {
                    spawnPos.y = terrain.SampleHeight(spawnPos) + terrain.transform.position.y;
                }
            }
            else if (terrain != null)
            {
                spawnPos = new Vector3(pos.x, terrain.SampleHeight(pos) + terrain.transform.position.y, pos.z);
            }
            else
            {
                continue;
            }

            float dist = Vector3.Distance(spawnPos, player.position);
            if (dist < minDistanceFromPlayer || dist > maxDistanceFromPlayer)
                continue;

            if (obstacleMask != 0 && Physics.CheckSphere(spawnPos + Vector3.up * 1f, 0.5f, obstacleMask, QueryTriggerInteraction.Ignore))
                continue;

            GameObject z = Instantiate(zombiePrefab, spawnPos, Quaternion.identity);
            alive++;
            z.AddComponent<SpawnTracker>().spawner = this;
            return;
        }

        Debug.LogWarning("ZombieSpawner: Failed to find a valid spawn position.");
    }

    public void OnZombieDestroyed() => alive--;
}

// Lets the spawner know when a zombie is gone so the cap stays accurate
public class SpawnTracker : MonoBehaviour
{
    public ZombieSpawner spawner;
    void OnDestroy() { if (spawner != null) spawner.OnZombieDestroyed(); }
}