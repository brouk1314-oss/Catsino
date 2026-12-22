using System;
using UnityEngine;

// The authored shell owns its floor and four wall sides. The generator only
// toggles each door cap; it never replaces the artist's wall geometry.
[DisallowMultipleComponent, RequireComponent(typeof(CasinoRoomLayout))]
public sealed class CasinoRoomShell : MonoBehaviour
{
    [Serializable]
    public sealed class Side
    {
        public Vector2Int direction;
        public Transform wall;
        [Tooltip("没有相邻房间时显示的封口。连接通道时由程序隐藏。")]
        public GameObject closedCap;
    }
    public Transform floor;
    public Side[] sides = Array.Empty<Side>();
    public bool HasFloor => floor && floor.IsChildOf(transform);
    public Side FindSide(Vector2Int direction)
    {
        if (sides != null) foreach (var side in sides)
            if (side != null && side.direction == direction && side.wall && side.wall.IsChildOf(transform) && side.closedCap && side.closedCap.transform.IsChildOf(side.wall)) return side;
        return null;
    }
    public void SetConnected(Vector2Int direction, bool connected)
    {
        var side = FindSide(direction);
        if (side != null)
        {
            side.closedCap.SetActive(!connected);
            var posts=transform.Find("墙体工作台柱子");
            if (posts)
            {
                var key=direction.x+"_"+direction.y;
                var doors=posts.Find("门边柱_"+key);
                var center=posts.Find("无门中柱_"+key);
                if (doors) doors.gameObject.SetActive(connected);
                if (center) center.gameObject.SetActive(!connected);
            }
        }
    }
    public void OpenAllDoors()
    {
        foreach (var direction in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) SetConnected(direction, true);
    }
}
