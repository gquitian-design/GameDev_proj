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
    public float minDistanceFromPlayer = 15f;
    public float maxDistanceFromPlayer = 30f;
    public Vector2 mapMin = new Vector2(0f, 0f);    // X/Z corner of the playable area
    public Vector2 mapMax = new Vector2(60f, 60f);  // opposite corner
    public LayerMask groundMask = ~0;

    float currentInterval;
    float timer;
    int alive;

    void Start()
    {
        currentInterval = startInterval;
        timer = currentInterval;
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
        for (int i = 0; i < 10; i++) // a few attempts to find a valid spot
        {
            Vector3 pos = new Vector3(
                Random.Range(mapMin.x, mapMax.x), 200f,
                Random.Range(mapMin.y, mapMax.y));

            // Drop onto the terrain so zombies spawn on the ground
            if (!Physics.Raycast(pos, Vector3.down, out RaycastHit hit, 500f, groundMask))
                continue;

            float dist = Vector3.Distance(hit.point, player.position);
            if (dist < minDistanceFromPlayer || dist > maxDistanceFromPlayer)
                continue;

            GameObject z = Instantiate(zombiePrefab, hit.point, Quaternion.identity);
            alive++;
            z.AddComponent<SpawnTracker>().spawner = this;
            return;
        }
    }

    public void OnZombieDestroyed() => alive--;
}

// Lets the spawner know when a zombie is gone so the cap stays accurate
public class SpawnTracker : MonoBehaviour
{
    public ZombieSpawner spawner;
    void OnDestroy() { if (spawner != null) spawner.OnZombieDestroyed(); }
}