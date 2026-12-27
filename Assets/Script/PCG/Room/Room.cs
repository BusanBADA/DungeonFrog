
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

    [Tooltip("미리 정해 둔 몬스터 생성 위치. 이 중에서 무작위로 고르며, 비어 있으면 방 안의 아무 곳에나 배치")]
    [SerializeField] private Transform[] enemySpawnPoints;

    [Header("Random Spawn Settings")]
    [SerializeField, Min(0f)] private float spawnMargin = 1.5f;
    [SerializeField, Min(0.1f)] private float minEnemySpacing = 2f;
    [SerializeField, Min(0f)] private float playerSpawnClearance = 4f;
    [SerializeField, Min(0.1f)] private float spawnCheckRadius = 0.7f;
    [SerializeField, Min(1)] private int maxPositionAttempts = 30;

    [Tooltip("몬스터가 겹치면 안 되는 벽과 장애물 레이어")]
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

    // 맵 생성기가 정해 준 몬스터 종류와 수. 정해 주지 않은 방은 enemyPrefabs에서 한 종류를 고른다.
    private bool hasEnemyPlan;
    private EnemyBase plannedEnemy;
    private int plannedEnemyCount;

    private bool enemiesPrepared;
    private bool enemiesActivated;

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

        RefreshAllDoors();
    }

    // =========================================================
    // Enemy Preparation
    // =========================================================

    /// <summary>이 방에 나올 몬스터를 정한다. count가 0이면 몬스터가 없는 일반 방이 된다.</summary>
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

        if (!hasEnemyPlan && (enemyPrefabs == null || enemyPrefabs.Length == 0))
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

        // 한 방에는 한 종류만 나온다.
        EnemyBase prefab = hasEnemyPlan ? plannedEnemy : GetRandomEnemyPrefab();
        List<Transform> freeSpawnPoints = GetSpawnPoints();

        Bounds bounds = roomBounds.GetWorldBounds();

        Debug.Log(
            $"[Room] {name}: 적 {targetCount}마리 랜덤 배치 시작"
        );

        usedSpawnPositions.Clear();

        for (int i = 0; i < targetCount; i++)
        {
            if (prefab == null)
                break;

            if (!TryTakeSpawnPoint(freeSpawnPoints, out Vector3 spawnPosition) &&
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
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                transform
            );

            if (enemy == null)
                continue;

            enemy.OnDied += HandleEnemyDied;

            preparedEnemies.Add(enemy);
            aliveEnemies.Add(enemy);

            usedSpawnPositions.Add(spawnPosition);

            // 전투 시작 전까지 비활성화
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

    private static bool TryTakeSpawnPoint(List<Transform> points, out Vector3 position)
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

            // 플레이어 시작 위치와 일정 거리 유지
            if (playerSpawnPoint != null)
            {
                Vector3 playerPosition = playerSpawnPoint.position;

                Vector2 candidateXZ =
                    new Vector2(candidate.x, candidate.z);

                Vector2 playerXZ =
                    new Vector2(playerPosition.x, playerPosition.z);

                if (Vector2.Distance(candidateXZ, playerXZ)
                    < playerSpawnClearance)
                {
                    continue;
                }
            }

            // 이미 배치된 적과 거리 확인
            bool overlapsEnemy = false;

            foreach (Vector3 usedPosition in usedSpawnPositions)
            {
                Vector2 candidateXZ =
                    new Vector2(candidate.x, candidate.z);

                Vector2 usedXZ =
                    new Vector2(usedPosition.x, usedPosition.z);

                if (Vector2.Distance(candidateXZ, usedXZ)
                    < minEnemySpacing)
                {
                    overlapsEnemy = true;
                    break;
                }
            }

            if (overlapsEnemy)
                continue;

            // 벽과 장애물 충돌 확인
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
        if (usedSpawnPositions == null)
            return;

        Gizmos.color = Color.yellow;

        foreach (Vector3 position in usedSpawnPositions)
        {
            Gizmos.DrawWireSphere(
                position,
                minEnemySpacing * 0.5f
            );
        }
    }
}
