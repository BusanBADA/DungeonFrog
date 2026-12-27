
using UnityEngine;

public class RoomSocket : MonoBehaviour
{
    [Header("Socket Settings")]
    [SerializeField] private RoomDoor door;

    private Room ownerRoom;

    public bool IsConnected => ConnectedSocket != null;
    public RoomSocket ConnectedSocket { get; private set; }
    public RoomDoor Door => door;

    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;
    public Vector3 Forward => transform.forward;
    public Vector3 Up => transform.up;
    public Room OwnerRoom => ownerRoom;

    public void SetOwnerRoom(Room room)
    {
        ownerRoom = room;

        Debug.Log(
            $"[RoomSocket] Owner 등록 | Socket: {name} | Room: {room.name}"
        );
    }

    public bool ConnectTo(RoomSocket other)
    {
        if (other == null || other == this)
            return false;

        if (IsConnected || other.IsConnected)
            return false;

        ConnectedSocket = other;
        other.ConnectedSocket = this;

        Debug.Log(
            $"[RoomSocket] 연결 완료 | {name} <-> {other.name}"
        );

        RefreshConnectedDoorStates();

        return true;
    }

    public void RefreshConnectedDoorStates()
    {
        Debug.Log(
            $"[RoomSocket] 문 갱신 요청 | {name} | " +
            $"Connected: {IsConnected}"
        );

        ApplyDoorState(this);

        if (ConnectedSocket != null)
            ApplyDoorState(ConnectedSocket);
    }

    private void ApplyDoorState(RoomSocket socket)
    {
        if (socket == null)
            return;

        if (socket.door == null)
        {
            Debug.LogError(
                $"[RoomSocket] Door 참조가 없습니다! Socket: {socket.name}"
            );
            return;
        }

        if (socket.ownerRoom == null)
        {
            Debug.LogError(
                $"[RoomSocket] OwnerRoom이 없습니다! Socket: {socket.name}"
            );

            socket.door.Lock();
            return;
        }

        // 전투 중에도 돌아가는 길은 막지 않는다 (기획서 공통 3.2)
        bool shouldOpen = true;

        Debug.Log(
            $"[RoomSocket] 문 상태 적용 | " +
            $"Socket: {socket.name} | " +
            $"Room: {socket.ownerRoom.name} | " +
            $"State: {socket.ownerRoom.State} | " +
            $"Door: {socket.door.name} | " +
            $"Open: {shouldOpen}"
        );

        if (shouldOpen)
            socket.door.Open();
        else
            socket.door.Lock();
    }

    public void SetConnectedDoorsOpen(bool open)
    {
        RefreshConnectedDoorStates();
    }

    public void Disconnect()
    {
        RoomSocket other = ConnectedSocket;

        ConnectedSocket = null;

        if (other != null && other.ConnectedSocket == this)
            other.ConnectedSocket = null;

        if (door != null)
            door.Lock();

        if (other != null && other.door != null)
            other.door.Lock();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = IsConnected ? Color.green : Color.yellow;
        Gizmos.DrawSphere(transform.position, 0.15f);

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, transform.forward * 2f);

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, transform.up);
    }
}
