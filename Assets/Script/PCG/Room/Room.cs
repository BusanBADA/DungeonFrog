
using System.Collections.Generic;
using UnityEngine;

public class Room : MonoBehaviour
{
    [Header("Room Components")]
    [SerializeField] private RoomSocket[] sockets;
    [SerializeField] private RoomDoor[] doors;

    [Header("Room Settings")]
    [SerializeField] private bool isSafeRoom;

    [Header("Enemy Spawn Settings")]
    [SerializeField] private EnemyBase[] enemyPrefabs;
    [SerializeField, Min(0)] private int minEnemyCount = 2;
    [SerializeField, Min(0)] private int maxEnemyCount = 5;

    [Tooltip("미리 정해 둔 몬스터 생성 위치")]
    [SerializeField] private Transform[] enemySpawnPoints;

    [Header("World Item Spawn Settings")]
    [SerializeField] private WorldItem worldItemPrefab;

    [SerializeField]
    private ItemType[] availableWorldItems =
    {
        ItemType.SubIngredient_A,
        ItemType.SubIngredient_B,
        ItemType.SubIngredient_C
    };

    [SerializeField, Min(0)]
    private int minWorldItemCount = 1;

    [SerializeField, Min(0)]
    private int maxWorldItemCount = 3;

    [SerializeField, Min(0.1f)]
    private float minWorldItemSpacing = 1.5f;

    [SerializeField, Min(0.1f)]
    private float worldItemCheckRadius = 0.35f;

    [SerializeField]
    private float worldItemHeightOffset = 0.15f;

    [SerializeField]
    private bool spawnItemsInSafeRoom = false;

    [Header("Random Spawn Settings")]
    [SerializeField, Min(0f)] private float spawnMargin = 1.5f;
    [SerializeField, Min(0.1f)] private float minEnemySpacing = 2f;
    [SerializeField, Min(0f)] private float playerSpawnClearance = 4f;
    [SerializeField, Min(0.1f)] private float spawnCheckRadius = 0.7f;
    [SerializeField, Min(1)] private int maxPositionAttempts = 30;

    [Tooltip("몬스터와 재료가 겹치면 안 되는 벽과 장애물 레이어")]
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Player Spawn")]
    [SerializeField] private Transform playerSpawnPoint;

    public Transform PlayerSpawnPoint => playerSpawnPoint;

    private readonly HashSet<EnemyBase> aliveEnemies =
        new HashSet<EnemyBase>();

    private readonly List<EnemyBase> preparedEnemies =
        new List<EnemyBase>();

    private readonly List<Vector3> usedSpawnPositions =
        new List<Vector3>();

    private readonly List<Vector3> usedWorldItemPositions =
        new List<Vector3>();

    private bool hasEnemyPlan;
    private EnemyBase plannedEnemy;
    private int plannedEnemyCount;

    private bool enemiesPrepared;
    private bool enemiesActivated;

    private bool worldItemsPrepared;
    private List<ItemType> plannedWorldItems;

    public RoomState State { get; private set; } =
        RoomState.NotEntered;

    public bool IsCleared => State == RoomState.Cleared;
    public bool IsSafeRoom => isSafeRoom;

    public RoomSocket[] Sockets => sockets;
    public RoomDoor[] Doors => doors;

    public int AliveEnemyCount => aliveEnemies.Count;

    private void Awake()
    {
        foreach (RoomSocket socket in sockets)
        {
            if (socket != null)
                socket.SetOwnerRoom(this);
        }

        if (isSafeRoom)
            State = RoomState.Cleared;
    }

    private void Start()
    {
        if (!isSafeRoom)
            PrepareEnemies();

        PrepareWorldItems();

        RefreshAllDoors();
    }

    // =========================================================
    // Enemy Preparation
    // =========================================================

    public void SetEnemyPlan(EnemyBase prefab, int count)
    {
        hasEnemyPlan = true;
        plannedEnemy = prefab;
        plannedEnemyCount = prefab != null ? count : 0;
    }

    private void PrepareEnemies()
    {
        if (enemiesPrepared)
            return;

        enemiesPrepared = true;

        if (hasEnemyPlan && plannedEnemyCount == 0)
            return;

        if (!hasEnemyPlan &&
            (enemyPrefabs == null || enemyPrefabs.Length == 0))
        {
            Debug.LogWarning(
                $"[Room] {name}: Enemy Prefab이 설정되지 않았습니다."
            );
            return;
        }

        RoomBounds roomBounds = GetComponent<RoomBounds>();

        if (roomBounds == null)
        {
            Debug.LogWarning(
                $"[Room] {name}: RoomBounds가 없습니다."
            );
            return;
        }

        int minCount = Mathf.Max(0, minEnemyCount);
        int maxCount = Mathf.Max(minCount, maxEnemyCount);

        int targetCount = hasEnemyPlan
            ? plannedEnemyCount
            : Random.Range(minCount, maxCount + 1);

        EnemyBase prefab = hasEnemyPlan
            ? plannedEnemy
            : GetRandomEnemyPrefab();

        List<Transform> freeSpawnPoints = GetSpawnPoints();

        Bounds bounds = roomBounds.GetWorldBounds();

        usedSpawnPositions.Clear();

        Debug.Log(
            $"[Room] {name}: 적 {targetCount}마리 랜덤 배치 시작"
        );

        for (int i = 0; i < targetCount; i++)
        {
            if (prefab == null)
                break;

            if (!TryTakeSpawnPoint(
                    freeSpawnPoints,
                    out Vector3 spawnPosition) &&
                !TryFindSpawnPosition(bounds, out spawnPosition))
            {
                Debug.LogWarning(
                    $"[Room] {name}: {i + 1}번째 적의 배치 위치를 찾지 못했습니다."
                );
                break;
            }

            EnemyBase enemy = Instantiate(
                prefab,
                spawnPosition,
                Quaternion.Euler(
                    0f,
                    Random.Range(0f, 360f),
                    0f
                ),
                transform
            );

            if (enemy == null)
                continue;

            enemy.OnDied += HandleEnemyDied;

            preparedEnemies.Add(enemy);
            aliveEnemies.Add(enemy);

            usedSpawnPositions.Add(spawnPosition);

            enemy.gameObject.SetActive(false);
        }

        Debug.Log(
            $"[Room] {name}: 적 {preparedEnemies.Count}마리 배치 완료"
        );
    }

    private List<Transform> GetSpawnPoints()
    {
        List<Transform> points = new List<Transform>();

        if (enemySpawnPoints != null)
        {
            foreach (Transform point in enemySpawnPoints)
            {
                if (point != null)
                    points.Add(point);
            }
        }

        return points;
    }

    private static bool TryTakeSpawnPoint(
        List<Transform> points,
        out Vector3 position)
    {
        position = Vector3.zero;

        if (points.Count == 0)
            return false;

        int index = Random.Range(0, points.Count);
        position = points[index].position;

        points.RemoveAt(index);

        return true;
    }

    private bool TryFindSpawnPosition(
        Bounds bounds,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        float minX = bounds.min.x + spawnMargin;
        float maxX = bounds.max.x - spawnMargin;

        float minZ = bounds.min.z + spawnMargin;
        float maxZ = bounds.max.z - spawnMargin;

        if (minX >= maxX || minZ >= maxZ)
            return false;

        float floorY = bounds.min.y;

        for (int attempt = 0; attempt < maxPositionAttempts; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(minX, maxX),
                floorY,
                Random.Range(minZ, maxZ)
            );

            if (!IsFarFromPlayer(candidate))
                continue;

            if (!IsFarFromPositions(
                    candidate,
                    usedSpawnPositions,
                    minEnemySpacing))
                continue;

            Vector3 checkPosition =
                candidate + Vector3.up * (spawnCheckRadius + 0.05f);

            bool blocked = Physics.CheckSphere(
                checkPosition,
                spawnCheckRadius,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            if (blocked)
                continue;

            spawnPosition = candidate;
            return true;
        }

        return false;
    }

    private EnemyBase GetRandomEnemyPrefab()
    {
        List<EnemyBase> validPrefabs =
            new List<EnemyBase>();

        foreach (EnemyBase prefab in enemyPrefabs)
        {
            if (prefab != null)
                validPrefabs.Add(prefab);
        }

        if (validPrefabs.Count == 0)
            return null;

        return validPrefabs[
            Random.Range(0, validPrefabs.Count)
        ];
    }

    // =========================================================
    // World Item Preparation
    // =========================================================

    /// <summary>이 방에 놓을 재료 수를 정해 둔 범위에서 뽑는다.</summary>
    public int RollWorldItemCount(System.Random random)
    {
        int minCount = Mathf.Max(0, minWorldItemCount);
        int maxCount = Mathf.Max(minCount, maxWorldItemCount);

        return random.Next(minCount, maxCount + 1);
    }

    /// <summary>놓을 재료를 맵 전체에서 나눠 정해 준다. 정해 주지 않은 방은 스스로 무작위로 놓는다.</summary>
    public void SetWorldItemPlan(List<ItemType> items)
    {
        plannedWorldItems = items;
    }

    private void PrepareWorldItems()
    {
        if (worldItemsPrepared)
            return;

        worldItemsPrepared = true;

        if (isSafeRoom && !spawnItemsInSafeRoom)
            return;

        if (worldItemPrefab == null)
        {
            Debug.LogWarning(
                $"[Room] {name}: WorldItem Prefab이 설정되지 않았습니다."
            );
            return;
        }

        if (availableWorldItems == null ||
            availableWorldItems.Length == 0)
        {
            Debug.LogWarning(
                $"[Room] {name}: 생성 가능한 재료가 없습니다."
            );
            return;
        }

        List<ItemType> validItems = new List<ItemType>();

        foreach (ItemType item in availableWorldItems)
        {
            if (item != ItemType.None)
                validItems.Add(item);
        }

        if (validItems.Count == 0)
        {
            Debug.LogWarning(
                $"[Room] {name}: 유효한 재료가 없습니다."
            );
            return;
        }

        RoomBounds roomBounds = GetComponent<RoomBounds>();

        if (roomBounds == null)
        {
            Debug.LogWarning(
                $"[Room] {name}: RoomBounds가 없어 재료를 생성할 수 없습니다."
            );
            return;
        }

        int minCount = Mathf.Max(0, minWorldItemCount);
        int maxCount = Mathf.Max(minCount, maxWorldItemCount);

        int targetCount = plannedWorldItems != null
            ? plannedWorldItems.Count
            : Random.Range(minCount, maxCount + 1);

        Bounds bounds = roomBounds.GetWorldBounds();

        usedWorldItemPositions.Clear();

        Debug.Log(
            $"[Room] {name}: 서브 재료 {targetCount}개 배치 시작"
        );

        for (int i = 0; i < targetCount; i++)
        {
            if (!TryFindWorldItemPosition(
                    bounds,
                    out Vector3 spawnPosition))
            {
                Debug.LogWarning(
                    $"[Room] {name}: {i + 1}번째 재료의 배치 위치를 찾지 못했습니다."
                );
                break;
            }

            ItemType selectedItem = plannedWorldItems != null
                ? plannedWorldItems[i]
                : validItems[Random.Range(0, validItems.Count)];

            WorldItem worldItem = Instantiate(
                worldItemPrefab,
                spawnPosition,
                Quaternion.Euler(
                    0f,
                    Random.Range(0f, 360f),
                    0f
                ),
                transform
            );

            if (worldItem == null)
                continue;

            worldItem.Initialize(selectedItem, 1);

            usedWorldItemPositions.Add(spawnPosition);

            Debug.Log(
                $"[Room] {name}: {ItemNames.Get(selectedItem)} 생성"
            );
        }

        Debug.Log(
            $"[Room] {name}: 서브 재료 배치 완료"
        );
    }

    private bool TryFindWorldItemPosition(
        Bounds bounds,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        float minX = bounds.min.x + spawnMargin;
        float maxX = bounds.max.x - spawnMargin;

        float minZ = bounds.min.z + spawnMargin;
        float maxZ = bounds.max.z - spawnMargin;

        if (minX >= maxX || minZ >= maxZ)
            return false;

        float floorY = bounds.min.y;

        for (int attempt = 0; attempt < maxPositionAttempts; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(minX, maxX),
                floorY + worldItemHeightOffset,
                Random.Range(minZ, maxZ)
            );

            if (!IsFarFromPlayer(candidate))
                continue;

            if (!IsFarFromPositions(
                    candidate,
                    usedWorldItemPositions,
                    minWorldItemSpacing))
                continue;

            if (!IsFarFromPositions(
                    candidate,
                    usedSpawnPositions,
                    minWorldItemSpacing))
                continue;

            Vector3 checkPosition =
                candidate + Vector3.up * worldItemCheckRadius;

            bool blocked = Physics.CheckSphere(
                checkPosition,
                worldItemCheckRadius,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            if (blocked)
                continue;

            spawnPosition = candidate;
            return true;
        }

        return false;
    }

    private bool IsFarFromPlayer(Vector3 position)
    {
        if (playerSpawnPoint == null)
            return true;

        Vector2 positionXZ =
            new Vector2(position.x, position.z);

        Vector2 playerXZ =
            new Vector2(
                playerSpawnPoint.position.x,
                playerSpawnPoint.position.z
            );

        return Vector2.Distance(positionXZ, playerXZ)
            >= playerSpawnClearance;
    }

    private static bool IsFarFromPositions(
        Vector3 position,
        List<Vector3> otherPositions,
        float minimumDistance)
    {
        Vector2 positionXZ =
            new Vector2(position.x, position.z);

        foreach (Vector3 otherPosition in otherPositions)
        {
            Vector2 otherXZ =
                new Vector2(otherPosition.x, otherPosition.z);

            if (Vector2.Distance(positionXZ, otherXZ)
                < minimumDistance)
            {
                return false;
            }
        }

        return true;
    }

    // =========================================================
    // Room Enter
    // =========================================================

    public void OnRoomEntered()
    {
        Debug.Log(
            $"[Room] 진입: {name} | State: {State}"
        );

        if (isSafeRoom || IsCleared)
            return;

        if (State == RoomState.InCombat)
            return;

        State = RoomState.InCombat;

        Debug.Log($"[Room] {name}: 전투 시작");

        RefreshAllDoors();

        ActivateEnemies();

        if (aliveEnemies.Count == 0)
            ClearRoom();
    }

    private void ActivateEnemies()
    {
        if (enemiesActivated)
            return;

        enemiesActivated = true;

        foreach (EnemyBase enemy in preparedEnemies)
        {
            if (enemy != null)
                enemy.gameObject.SetActive(true);
        }

        Debug.Log(
            $"[Room] {name}: 적 {aliveEnemies.Count}마리 활성화"
        );
    }

    // =========================================================
    // Enemy Death
    // =========================================================

    private void HandleEnemyDied(EnemyBase enemy)
    {
        if (enemy == null)
            return;

        enemy.OnDied -= HandleEnemyDied;

        aliveEnemies.Remove(enemy);
        preparedEnemies.Remove(enemy);

        Debug.Log(
            $"[Room] {name}: 남은 적 {aliveEnemies.Count}마리"
        );

        if (State == RoomState.InCombat &&
            aliveEnemies.Count == 0)
        {
            ClearRoom();
        }
    }

    // =========================================================
    // Room Clear
    // =========================================================

    public void ClearRoom()
    {
        if (IsCleared)
            return;

        State = RoomState.Cleared;

        RefreshAllDoors();

        Debug.Log($"[Room] {name}: 클리어!");
    }

    // =========================================================
    // Door Control
    // =========================================================

    public void RefreshAllDoors()
    {
        Debug.Log(
            $"[Room] 문 전체 갱신 시작 | {name} | State: {State}"
        );

        foreach (RoomSocket socket in sockets)
        {
            if (socket == null)
                continue;

            Debug.Log(
                $"[Room] Socket: {socket.name} | " +
                $"Connected: {socket.IsConnected} | " +
                $"Door: {(socket.Door != null ? socket.Door.name : "NULL")}"
            );

            if (socket.IsConnected)
            {
                socket.RefreshConnectedDoorStates();
            }
            else if (socket.Door != null)
            {
                Debug.Log(
                    $"[Room] 미연결 소켓 문 잠금: {socket.Door.name}"
                );

                socket.Door.Lock();
            }
        }

        foreach (RoomDoor door in doors)
        {
            if (door == null)
                continue;

            bool connected = IsConnectedDoor(door);

            Debug.Log(
                $"[Room] Doors 배열 검사 | " +
                $"Door: {door.name} | Connected: {connected}"
            );

            if (!connected)
            {
                Debug.LogWarning(
                    $"[Room] 연결된 소켓의 Door로 인식되지 않아 잠급니다: {door.name}"
                );

                door.Lock();
            }
        }
    }

    private bool IsConnectedDoor(RoomDoor door)
    {
        foreach (RoomSocket socket in sockets)
        {
            if (socket == null || !socket.IsConnected)
                continue;

            if (socket.Door == door)
                return true;
        }

        return false;
    }

    public void OpenAllDoors()
    {
        RefreshAllDoors();
    }

    public void LockAllDoors()
    {
        RefreshAllDoors();
    }

    // =========================================================
    // Safe Room
    // =========================================================

    public void SetSafeRoom()
    {
        isSafeRoom = true;
        State = RoomState.Cleared;

        RefreshAllDoors();
    }

    // =========================================================
    // Utility
    // =========================================================

    public bool ContainsPosition(Vector3 position)
    {
        RoomBounds bounds = GetComponent<RoomBounds>();

        if (bounds == null)
            return false;

        return bounds.GetWorldBounds().Contains(position);
    }

    private void OnDestroy()
    {
        foreach (EnemyBase enemy in preparedEnemies)
        {
            if (enemy != null)
                enemy.OnDied -= HandleEnemyDied;
        }

        aliveEnemies.Clear();
        preparedEnemies.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        foreach (Vector3 position in usedSpawnPositions)
        {
            Gizmos.DrawWireSphere(
                position,
                minEnemySpacing * 0.5f
            );
        }

        Gizmos.color = Color.cyan;

        foreach (Vector3 position in usedWorldItemPositions)
        {
            Gizmos.DrawWireSphere(
                position,
                minWorldItemSpacing * 0.5f
            );
        }
    }
}
