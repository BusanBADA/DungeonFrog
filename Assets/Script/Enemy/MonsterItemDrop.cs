
using UnityEngine;

public class MonsterItemDrop : MonoBehaviour
{
    [Header("Drop Settings")]
    [SerializeField] private ItemType dropItem = ItemType.None;
    [SerializeField, Min(1)] private int dropAmount = 1;

    [Header("World Item")]
    [SerializeField] private WorldItem worldItemPrefab;

    [Header("Spawn Settings")]
    [Tooltip("바닥에서 띄우는 높이")]
    [SerializeField] private float spawnHeight = 0.5f;
    [SerializeField] private float randomSpawnRadius = 0.3f;

    private EnemyBase enemy;
    private Transform room;
    private MonsterDropTracker tracker;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();

        if (enemy == null)
        {
            Debug.LogError(
                $"[{name}] EnemyBase 컴포넌트를 찾을 수 없습니다."
            );
        }

        if (dropItem == ItemType.None)
            return;

        room = transform.parent != null ? transform.parent : transform;
        tracker = MonsterDropTracker.Current;
        tracker.Register(room, dropItem);
    }

    private void OnEnable()
    {
        if (enemy != null)
            enemy.OnDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        if (enemy != null)
            enemy.OnDied -= HandleEnemyDied;
    }

    private void OnDestroy()
    {
        // 죽지 않고 사라진 경우. 죽을 때는 HandleEnemyDied에서 뺀다.
        if (tracker != null)
            tracker.Remove(room, dropItem);
    }

    private void HandleEnemyDied(EnemyBase deadEnemy)
    {
        if (tracker == null)
            return;

        bool drops = tracker.RollDrop(room, dropItem);
        tracker = null;

        if (!drops)
            return;

        if (worldItemPrefab == null)
        {
            Debug.LogError(
                $"[{name}] WorldItem Prefab이 설정되지 않았습니다."
            );
            return;
        }

        Vector2 randomOffset = Random.insideUnitCircle * randomSpawnRadius;

        Vector3 spawnPosition = deadEnemy.transform.position +
            new Vector3(randomOffset.x, 0f, randomOffset.y);

        // 공중에 뜨지 않게 바로 아래 바닥에 놓는다.
        if (Physics.Raycast(spawnPosition, Vector3.down, out RaycastHit floor, 10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            spawnPosition = floor.point;

        spawnPosition += Vector3.up * spawnHeight;

        WorldItem worldItem = Instantiate(
            worldItemPrefab,
            spawnPosition,
            Quaternion.identity
        );

        worldItem.Initialize(dropItem, dropAmount);

        Debug.Log(
            $"[{name}] 아이템 드롭: {dropItem} x {dropAmount}"
        );
    }
}
