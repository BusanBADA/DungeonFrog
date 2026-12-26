using UnityEngine;

public class PlayerRoomDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float checkInterval = 0.2f;

    private Room currentRoom;
    private float nextCheckTime;

    private void Update()
    {
        if (Time.time < nextCheckTime)
            return;

        nextCheckTime = Time.time + checkInterval;

        DetectRoom();
    }

    private void DetectRoom()
    {
        Room[] rooms = FindObjectsByType<Room>(
            FindObjectsSortMode.None
        );

        Room detectedRoom = null;

        Debug.Log(
            $"[PlayerRoomDetector] 검사 시작 | " +
            $"플레이어 위치: {transform.position} | " +
            $"검색된 방 개수: {rooms.Length}"
        );

        foreach (Room room in rooms)
        {
            if (room == null)
                continue;

            bool contains = room.ContainsPosition(transform.position);

            Debug.Log(
                $"[PlayerRoomDetector] {room.name} | " +
                $"ContainsPosition: {contains} | " +
                $"State: {room.State}"
            );
            Debug.Log(
                $"[Room Check] Player: {transform.position}, " +
                $"Room: {room.name}, " +
                $"Bounds Center: {room.GetComponent<RoomBounds>().GetWorldBounds().center}, " +
                $"Bounds Size: {room.GetComponent<RoomBounds>().GetWorldBounds().size}"
            );
            if (contains)
            {
                detectedRoom = room;
                break;
            }
        }

        if (detectedRoom == null)
        {
            Debug.LogWarning(
                "[PlayerRoomDetector] 플레이어가 어떤 방에도 감지되지 않았습니다."
            );
            return;
        }

        if (detectedRoom == currentRoom)
            return;

        currentRoom = detectedRoom;

        Debug.Log($"[PlayerRoomDetector] 방 진입 감지: {currentRoom.name}");

        currentRoom.OnRoomEntered();
    }
}