using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 맵마다 하급, 중급, 고급 향신료 상자를 하나씩 놓는다. 스테이지 1은 정해진 방, 2와 3은 무작위 방이다.
/// 놓을 자리는 방 프리팹 바로 아래의 SpiceBoxPoint1, SpiceBoxPoint2 같은 빈 오브젝트이며,
/// 파란 화살표(+z)가 상자의 앞이다.
/// </summary>
public static class SpiceBoxPlacer
{
    private const string PrefabPath = "Prefabs/Objects/SpiceBox";
    private const string PointName = "SpiceBoxPoint";

    // 자리가 없는 방에서 벽 구석을 찾을 때 벽에서 떨어지는 거리(m)
    private const float CornerInset = 1.3f;

    // 스테이지 1에서 하급, 중급, 고급 상자가 있는 방 (스테이지 1 기획서)
    private static readonly string[] Stage1Rooms = { "C1", "A1", "A3" };

    public static void Place(List<Room> rooms, int stage, System.Random random)
    {
        SpiceBox prefab = Resources.Load<SpiceBox>(PrefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[SpiceBox] Resources/{PrefabPath} 가 없습니다.");
            return;
        }

        List<Room> dungeonRooms = rooms.FindAll(room => !room.IsSafeRoom);

        // 구석을 찾을 때 방금 만든 방의 콜라이더 위치를 맞춘다.
        Physics.SyncTransforms();

        for (int grade = 1; grade <= SpiceItems.GradeCount && dungeonRooms.Count > 0; grade++)
        {
            Room room = stage == 1 ? dungeonRooms.Find(found => found.name == Stage1Rooms[grade - 1]) : null;

            if (room == null)
                room = dungeonRooms[random.Next(dungeonRooms.Count)];

            // 한 방에 상자를 두 개 놓지 않는다.
            dungeonRooms.Remove(room);

            FindPlace(room, stage == 1 ? null : random, out Vector3 position, out Quaternion rotation);
            SpiceBox box = Object.Instantiate(prefab, position, rotation, room.transform);
            box.Initialize(SpiceItems.FromGrade(grade));

            Debug.Log($"[SpiceBox] {ItemNames.Get(box.Spice)} 상자: {room.name}");
        }
    }

    // random이 없으면 항상 첫 자리를 고른다.
    private static void FindPlace(Room room, System.Random random, out Vector3 position, out Quaternion rotation)
    {
        List<Transform> points = room.transform.Cast<Transform>()
            .Where(child => child.name.StartsWith(PointName)).OrderBy(child => child.name).ToList();

        if (points.Count > 0)
        {
            Transform point = points[random != null ? random.Next(points.Count) : 0];
            position = point.position;
            rotation = point.rotation;
            return;
        }

        Bounds bounds = room.GetComponent<RoomBounds>().GetWorldBounds();
        Vector3 center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        position = center;

        for (int i = 0; i < 4; i++)
        {
            Vector3 side = new Vector3(i < 2 ? -1f : 1f, 0f, i % 2 == 0 ? -1f : 1f);
            position = center + new Vector3(
                side.x * (bounds.extents.x - CornerInset), 0f, side.z * (bounds.extents.z - CornerInset));

            if (!Physics.CheckBox(position + Vector3.up * 0.6f, Vector3.one * 0.45f, Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                break;
        }

        rotation = Quaternion.LookRotation(center - position);
    }
}
