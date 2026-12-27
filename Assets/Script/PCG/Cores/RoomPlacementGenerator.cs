
using System;
using System.Collections.Generic;
using UnityEngine;

public class RoomPlacementGenerator : MonoBehaviour
{
    [Header("Start Room")]
    [SerializeField] private Room startRoomPrefab;

    [Header("Normal Room Prefabs")]
    [SerializeField] private Room[] roomPrefabs;

    [Header("Stage")]
    [Tooltip("스테이지 1은 고정 맵, 2와 3은 방을 무작위로 이어 붙인 맵")]
    [SerializeField, Range(1, 3)] private int stageNumber = 1;

    [Tooltip("스테이지 1의 3×3 고정 맵에 쓰는 방. 네 변의 가운데에 소켓이 있는 정사각형이어야 한다.")]
    [SerializeField] private Room fixedRoomPrefab;

    [Tooltip("스테이지 1의 칸마다 쓰는 방. 순서는 C1, C2, C3, B1, B2, B3, A1, A2, A3. 비워 둔 칸은 위의 방을 쓴다.")]
    [SerializeField] private Room[] fixedRoomPrefabs;

    [Header("Enemies")]
    [SerializeField] private EnemyBase wolfPrefab;
    [SerializeField] private EnemyBase mermanPrefab;
    [SerializeField] private EnemyBase treantPrefab;

    [Header("Generation Settings")]
    [SerializeField, Min(1)] private int targetRoomCount = 10;
    [SerializeField, Min(1)] private int maxAttemptsPerSocket = 20;

    [Tooltip("게임 시작 시 자동으로 새로운 Seed를 생성할지 여부")]
    [SerializeField] private bool randomizeSeedOnPlay = true;

    [SerializeField] private int seed = 12345;

    [Header("Start Room Settings")]
    [Tooltip("StartRoom은 기본 방향으로 생성합니다.")]
    [SerializeField] private Vector3 startRoomEulerAngles = Vector3.zero;

    [Header("Debug")]
    [SerializeField] private bool showSocketDebug = true;

    [Header("Player Spawn")]
    [SerializeField] private GameObject playerPrefab;

    private const int MaxMapAttempts = 20;

    private readonly List<Room> spawnedRooms = new List<Room>();

    private System.Random random;
    private Transform generatedRoot;
    private MonsterSettings monsterSettings;

    private void Start()
    {
        if (randomizeSeedOnPlay)
        {
            seed = unchecked((int)DateTime.UtcNow.Ticks);
        }

        // 현자의 심사를 통과해 넘어온 스테이지. 인스펙터에서 더 높은 번호를 고르면 그 번호로 시험할 수 있다.
        stageNumber = Mathf.Max(stageNumber, SaveSystem.CurrentStage);

        Debug.Log($"[PCG] 이번 던전 Seed: {seed}");

        Generate();
    }

    // =========================================================
    // Generate
    // =========================================================

    [ContextMenu("Generate Dungeon")]
    public void Generate()
    {
        Debug.Log("[PCG] 던전 생성 시작");

        Clear();
        CreateGeneratedRoot();
        monsterSettings = MonsterSettings.Load();
        MonsterDropTracker.Begin(stageNumber);

        if (startRoomPrefab == null)
        {
            Debug.LogError("[PCG] StartRoom Prefab이 없습니다.");
            return;
        }

        if (roomPrefabs == null || roomPrefabs.Length == 0)
        {
            Debug.LogError("[PCG] 일반 방 Prefab이 없습니다.");
            return;
        }

        if (transform.lossyScale != Vector3.one)
        {
            Debug.LogWarning(
                "[PCG] RoomPlacementGenerator의 Scale은 (1,1,1)을 권장합니다."
            );
        }

        // 방 개수나 몬스터 배치 조건을 못 채운 맵은 버리고 다시 만든다 (기획서 공통 1.7)
        for (int attempt = 1; !BuildMap(); attempt++)
        {
            if (attempt >= MaxMapAttempts)
            {
                Debug.LogError("[PCG] 조건을 만족하는 맵을 만들지 못했습니다.");
                break;
            }

            seed = random.Next();
            Clear();
        }

        PlanWorldItems();
        SpiceBoxPlacer.Place(spawnedRooms, stageNumber, random);

        // 모든 방의 소켓 소유자 등록이 끝난 후 문 상태 갱신
        foreach (Room room in spawnedRooms)
        {
            if (room != null)
                room.RefreshAllDoors();
        }

        SpawnPlayer();
    }

    private bool BuildMap()
    {
        random = new System.Random(seed);

        // 1. StartRoom 생성
        Room startRoom = Instantiate(
            startRoomPrefab,
            Vector3.zero,
            Quaternion.Euler(startRoomEulerAngles),
            generatedRoot
        );

        startRoom.name = "StartRoom";

        if (startRoom.Sockets == null ||
            startRoom.Sockets.Length == 0)
        {
            Debug.LogError("[PCG] StartRoom에 등록된 소켓이 없습니다.");
            DestroyRoom(startRoom.gameObject);
            return false;
        }

        if (startRoom.GetComponent<RoomBounds>() == null)
        {
            Debug.LogError("[PCG] StartRoom에 RoomBounds가 없습니다.");
            DestroyRoom(startRoom.gameObject);
            return false;
        }

        // StartRoom은 안전 구역으로 설정
        startRoom.SetSafeRoom();

        spawnedRooms.Add(startRoom);

        Debug.Log(
            $"[PCG] StartRoom 생성 완료. " +
            $"소켓 수: {startRoom.Sockets.Length}"
        );

        if (stageNumber == 1)
            return BuildFixedMap(startRoom);

        // 2. 일반 방 생성
        int failedAttempts = 0;
        int maxFailedAttempts =
            targetRoomCount * maxAttemptsPerSocket;

        while (spawnedRooms.Count < targetRoomCount &&
               failedAttempts < maxFailedAttempts)
        {
            List<RoomSocket> availableSockets =
                GetAvailableSockets();

            if (availableSockets.Count == 0)
            {
                Debug.LogWarning(
                    "[PCG] 연결 가능한 소켓이 없습니다."
                );
                break;
            }

            RoomSocket targetSocket =
                availableSockets[random.Next(availableSockets.Count)];

            if (!TryPlaceRoom(targetSocket))
            {
                failedAttempts++;
            }
        }

        Debug.Log(
            $"[PCG] 생성 완료: {spawnedRooms.Count}/{targetRoomCount}\n" +
            $"Seed: {seed}\n" +
            $"실패 횟수: {failedAttempts}"
        );

        return spawnedRooms.Count >= targetRoomCount &&
               AssignEnemies(startRoom);
    }

    // =========================================================
    // Enemy Assignment
    // =========================================================

    // 입구 방을 뺀 방들에 늑대, 어인, 걷는 나무를 한 방에 한 종류씩 나눈다.
    // 종류마다 나오는 방의 수와 방마다 나오는 몬스터 수는 MonsterSettings에서 정한다.
    private bool AssignEnemies(Room startRoom)
    {
        List<Room> candidates = new List<Room>();

        foreach (Room room in spawnedRooms)
        {
            if (room == startRoom)
                continue;

            room.SetEnemyPlan(null, 0);

            if (!IsConnected(room, startRoom))
                candidates.Add(room);
        }

        EnemyBase[] kinds = { wolfPrefab, mermanPrefab, treantPrefab };

        MonsterSettings.Stage stage = monsterSettings.GetStage(stageNumber);
        int roomCount = kinds.Length * stage.roomsPerKind;

        if (candidates.Count < roomCount ||
            Array.Exists(kinds, kind => kind == null))
        {
            Debug.LogError("[PCG] 몬스터를 배치할 방이나 몬스터 Prefab이 모자랍니다.");
            return false;
        }

        Shuffle(candidates);

        for (int i = 0; i < roomCount; i++)
            candidates[i].SetEnemyPlan(kinds[i % kinds.Length], stage.monstersPerRoom);

        return true;
    }

    // 버섯, 조개, 고추를 종류마다 최소 수(MonsterSettings)만큼 먼저 넣고, 나머지는 무작위로 채워 방에 나눈다.
    private void PlanWorldItems()
    {
        List<Room> rooms = spawnedRooms.FindAll(room => !room.IsSafeRoom);

        if (rooms.Count == 0)
            return;

        ItemType[] kinds =
        {
            ItemType.SubIngredient_A,
            ItemType.SubIngredient_B,
            ItemType.SubIngredient_C
        };

        List<ItemType> items = new List<ItemType>();

        foreach (ItemType kind in kinds)
        {
            for (int i = 0; i < monsterSettings.MinGatherPerMap; i++)
                items.Add(kind);
        }

        int[] counts = rooms.ConvertAll(room => room.RollWorldItemCount(random)).ToArray();
        int total = 0;

        foreach (int count in counts)
            total += count;

        // 방에 놓을 자리가 최소 수보다 적으면 무작위 방에 더 놓는다.
        for (; total < items.Count; total++)
            counts[random.Next(counts.Length)]++;

        while (items.Count < total)
            items.Add(kinds[random.Next(kinds.Length)]);

        Shuffle(items);

        int next = 0;

        for (int i = 0; i < rooms.Count; i++)
        {
            rooms[i].SetWorldItemPlan(items.GetRange(next, counts[i]));
            next += counts[i];
        }
    }

    private static bool IsConnected(Room room, Room other)
    {
        foreach (RoomSocket socket in room.Sockets)
        {
            if (socket != null &&
                socket.IsConnected &&
                socket.ConnectedSocket.OwnerRoom == other)
            {
                return true;
            }
        }

        return false;
    }

    // =========================================================
    // Stage 1 Fixed Map
    // =========================================================

    // 안전 구역에서 보았을 때의 배치 (기획서 공통 1.7)
    //   A1 A2 A3    A2 어인
    //   B1 B2 B3    B1 늑대, B3 걷는 나무
    //   C1 C2 C3    C2 입구 방
    //      HUB
    private bool BuildFixedMap(Room startRoom)
    {
        if (fixedRoomPrefab == null)
        {
            Debug.LogError("[PCG] 스테이지 1 고정 맵의 방 Prefab이 없습니다.");
            return false;
        }

        RoomSocket hubSocket = startRoom.Sockets[0];

        Room entry = Instantiate(GetFixedRoomPrefab(0, 1), generatedRoot);
        RoomSocket entrySocket = entry.Sockets[0];
        AlignSockets(entry.transform, entrySocket, hubSocket);

        Vector3 up = hubSocket.Forward;
        Vector3 right = Vector3.Cross(Vector3.up, up);
        float roomSize =
            2f * Vector3.Dot(entry.transform.position - entrySocket.Position, up);

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                bool isEntry = row == 0 && column == 1;

                Room room = isEntry
                    ? entry
                    : Instantiate(
                        GetFixedRoomPrefab(row, column),
                        entry.transform.position +
                        (up * row + right * (column - 1)) * roomSize,
                        entry.transform.rotation,
                        generatedRoot
                    );

                room.name = $"{"CBA"[row]}{column + 1}";
                room.SetEnemyPlan(
                    GetFixedEnemy(room.name),
                    monsterSettings.GetStage(stageNumber).monstersPerRoom
                );
                spawnedRooms.Add(room);
            }
        }

        ConnectTouchingSockets();
        return true;
    }

    private Room GetFixedRoomPrefab(int row, int column)
    {
        int index = row * 3 + column;

        return fixedRoomPrefabs != null &&
               index < fixedRoomPrefabs.Length &&
               fixedRoomPrefabs[index] != null
            ? fixedRoomPrefabs[index]
            : fixedRoomPrefab;
    }

    private EnemyBase GetFixedEnemy(string roomName)
    {
        switch (roomName)
        {
            case "A2": return mermanPrefab;
            case "B1": return wolfPrefab;
            case "B3": return treantPrefab;
            default: return null;
        }
    }

    // 맞닿은 소켓끼리 연결한다.
    private void ConnectTouchingSockets()
    {
        List<RoomSocket> open = GetAvailableSockets();

        for (int i = 0; i < open.Count; i++)
        {
            for (int j = i + 1; j < open.Count; j++)
            {
                if (Vector3.Distance(open[i].Position, open[j].Position) < 0.1f)
                    open[i].ConnectTo(open[j]);
            }
        }
    }

    // =========================================================
    // Generated Root
    // =========================================================

    private void CreateGeneratedRoot()
    {
        if (generatedRoot != null)
            return;

        Transform existingRoot =
            transform.Find("GeneratedDungeon");

        if (existingRoot != null)
        {
            generatedRoot = existingRoot;
            return;
        }

        GameObject root =
            new GameObject("GeneratedDungeon");

        generatedRoot = root.transform;

        generatedRoot.SetParent(transform, false);
        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;
    }

    // =========================================================
    // Try Place Room
    // =========================================================

    private bool TryPlaceRoom(RoomSocket targetSocket)
    {
        if (targetSocket == null || targetSocket.IsConnected)
            return false;

        for (int attempt = 0;
             attempt < maxAttemptsPerSocket;
             attempt++)
        {
            Room prefab = GetRandomNormalRoomPrefab();

            if (prefab == null)
                return false;

            Room candidate = Instantiate(
                prefab,
                Vector3.zero,
                Quaternion.identity,
                generatedRoot
            );

            candidate.name = prefab.name;

            // 배치 검증 중에는 비활성화
            candidate.gameObject.SetActive(false);

            RoomSocket[] candidateSockets =
                candidate.Sockets;

            if (candidateSockets == null ||
                candidateSockets.Length == 0)
            {
                Debug.LogWarning(
                    $"[PCG] {prefab.name}: 소켓이 없습니다."
                );

                DestroyRoom(candidate.gameObject);
                continue;
            }

            if (candidate.GetComponent<RoomBounds>() == null)
            {
                Debug.LogError(
                    $"[PCG] {prefab.name}: RoomBounds가 없습니다."
                );

                DestroyRoom(candidate.gameObject);
                continue;
            }

            List<RoomSocket> shuffledSockets =
                new List<RoomSocket>(candidateSockets);

            Shuffle(shuffledSockets);

            bool placed = false;

            foreach (RoomSocket candidateSocket in shuffledSockets)
            {
                if (candidateSocket == null ||
                    candidateSocket.IsConnected)
                {
                    continue;
                }

                // 소켓 위치와 방향 정렬
                AlignSockets(
                    candidate.transform,
                    candidateSocket,
                    targetSocket
                );

                if (showSocketDebug)
                {
                    DebugSocketAlignment(
                        candidateSocket,
                        targetSocket
                    );
                }

                // 기존 방과 충돌하는지 검사
                if (!CanPlace(candidate))
                    continue;

                // 소켓 연결
                if (!targetSocket.ConnectTo(candidateSocket))
                {
                    Debug.LogWarning(
                        "[PCG] 소켓 연결에 실패했습니다."
                    );

                    DestroyRoom(candidate.gameObject);
                    return false;
                }

                // 배치 성공
                candidate.gameObject.SetActive(true);

                spawnedRooms.Add(candidate);

                Debug.Log(
                    $"[PCG] 방 배치 성공: {candidate.name}\n" +
                    $"연결 소켓: {targetSocket.name} <-> " +
                    $"{candidateSocket.name}"
                );

                placed = true;
                break;
            }

            if (placed)
                return true;

            DestroyRoom(candidate.gameObject);
        }

        Debug.LogWarning(
            $"[PCG] {targetSocket.name} 연결 실패"
        );

        return false;
    }

    // =========================================================
    // Select Normal Room
    // =========================================================

    private Room GetRandomNormalRoomPrefab()
    {
        List<Room> validPrefabs = new List<Room>();

        foreach (Room prefab in roomPrefabs)
        {
            if (prefab == null)
                continue;

            // StartRoom은 일반 방으로 사용하지 않음
            if (prefab == startRoomPrefab)
                continue;

            validPrefabs.Add(prefab);
        }

        if (validPrefabs.Count == 0)
        {
            Debug.LogError(
                "[PCG] 사용할 수 있는 일반 방 Prefab이 없습니다."
            );

            return null;
        }

        return validPrefabs[random.Next(validPrefabs.Count)];
    }

    // =========================================================
    // Socket Alignment
    // =========================================================

    private void AlignSockets(
        Transform roomRoot,
        RoomSocket candidateSocket,
        RoomSocket targetSocket)
    {
        // 새 방 소켓의 로컬 회전 저장
        Quaternion localSocketRotation =
            Quaternion.Inverse(roomRoot.rotation) *
            candidateSocket.Rotation;

        // 기존 소켓의 반대 방향을 바라보도록 설정
        Quaternion desiredSocketRotation =
            Quaternion.LookRotation(
                -targetSocket.Forward,
                targetSocket.Up
            );

        // 새 방의 최종 회전
        roomRoot.rotation =
            desiredSocketRotation *
            Quaternion.Inverse(localSocketRotation);

        // 회전 이후 소켓과 Root 사이의 월드 위치 차이
        Vector3 socketOffset =
            candidateSocket.Position - roomRoot.position;

        // 두 소켓 위치 일치
        roomRoot.position =
            targetSocket.Position - socketOffset;
    }

    // =========================================================
    // Socket Debug
    // =========================================================

    private void DebugSocketAlignment(
        RoomSocket candidateSocket,
        RoomSocket targetSocket)
    {
        float positionError =
            Vector3.Distance(
                candidateSocket.Position,
                targetSocket.Position
            );

        float directionDot =
            Vector3.Dot(
                candidateSocket.Forward.normalized,
                targetSocket.Forward.normalized
            );

        Debug.Log(
            $"[PCG] 소켓 정렬 검사\n" +
            $"위치 오차: {positionError:F4}m\n" +
            $"방향 Dot: {directionDot:F4}\n" +
            $"기존 Forward: {targetSocket.Forward}\n" +
            $"새 Forward: {candidateSocket.Forward}"
        );
    }

    // =========================================================
    // Collision
    // =========================================================

    private bool CanPlace(Room candidate)
    {
        RoomBounds candidateBounds =
            candidate.GetComponent<RoomBounds>();

        if (candidateBounds == null)
        {
            Debug.LogError(
                $"[PCG] {candidate.name}에 RoomBounds가 없습니다."
            );

            return false;
        }

        Bounds newBounds =
            candidateBounds.GetWorldBounds();

        foreach (Room existingRoom in spawnedRooms)
        {
            if (existingRoom == null)
                continue;

            RoomBounds existingBounds =
                existingRoom.GetComponent<RoomBounds>();

            if (existingBounds == null)
                continue;

            Bounds existing =
                existingBounds.GetWorldBounds();

            Vector3 delta =
                newBounds.center - existing.center;

            Vector3 combined =
                newBounds.extents + existing.extents;

            const float tolerance = 0.02f;

            bool overlaps =
                Mathf.Abs(delta.x) < combined.x - tolerance &&
                Mathf.Abs(delta.y) < combined.y - tolerance &&
                Mathf.Abs(delta.z) < combined.z - tolerance;

            if (overlaps)
            {
                Debug.Log(
                    $"[PCG] Bounds 충돌: {candidate.name} / " +
                    $"{existingRoom.name}\n" +
                    $"새 방: {newBounds}\n" +
                    $"기존 방: {existing}"
                );

                return false;
            }
        }

        return true;
    }

    // =========================================================
    // Available Sockets
    // =========================================================

    private List<RoomSocket> GetAvailableSockets()
    {
        List<RoomSocket> result =
            new List<RoomSocket>();

        foreach (Room room in spawnedRooms)
        {
            if (room == null || room.Sockets == null)
                continue;

            foreach (RoomSocket socket in room.Sockets)
            {
                if (socket != null && !socket.IsConnected)
                    result.Add(socket);
            }
        }

        return result;
    }

    // =========================================================
    // Shuffle
    // =========================================================

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);

            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    // =========================================================
    // Destroy
    // =========================================================

    private void DestroyRoom(GameObject target)
    {
        if (target == null)
            return;

        if (Application.isPlaying)
            Destroy(target);
        else
            DestroyImmediate(target);
    }

    // =========================================================
    // Clear
    // =========================================================

    [ContextMenu("Clear Generated Dungeon")]
    public void Clear()
    {
        spawnedRooms.Clear();

        if (generatedRoot == null)
        {
            Transform existingRoot =
                transform.Find("GeneratedDungeon");

            if (existingRoot != null)
                generatedRoot = existingRoot;
        }

        if (generatedRoot == null)
            return;

        // 이전에 생성된 방 모두 제거
        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
        {
            GameObject child =
                generatedRoot.GetChild(i).gameObject;

            DestroyRoom(child);
        }

        Debug.Log("[PCG] 이전 던전 정리 완료");
    }
    private void SpawnPlayer()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("[PCG] Player Prefab이 설정되지 않았습니다.");
            return;
        }

        if (spawnedRooms.Count == 0)
        {
            Debug.LogError("[PCG] 생성된 방이 없습니다.");
            return;
        }

        Room startRoom = spawnedRooms[0];

        if (startRoom.PlayerSpawnPoint == null)
        {
            Debug.LogError("[PCG] StartRoom에 PlayerSpawnPoint가 설정되지 않았습니다.");
            return;
        }

        Transform spawnPoint = startRoom.PlayerSpawnPoint;

        GameObject player = Instantiate(
            playerPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        player.name = "Player";

        Debug.Log("[PCG] 플레이어가 StartRoom에 생성되었습니다.");
    }
}
