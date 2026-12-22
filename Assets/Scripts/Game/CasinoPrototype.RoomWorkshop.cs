using UnityEngine;

public sealed partial class CasinoPrototype
{
#if UNITY_EDITOR
    // Uses the production graph, geometry, spawn and combat code. The override
    // applies only to this play session; it never changes the shared room pool.
    public void BeginRoomWorkshopTest(CasinoRoomLayout template)
    {
        if (template)
        {
            roomPool.Clear();
            roomPool.Add(template);
        }
        ResetRoomDraw();
        bag.Clear();
        bag.Add(CreateWeapon(0, -1));
        bag.Add(CreateWeapon(1, -1));
        slot = 0;
        BeginDungeon(CasinoRouteMap.RoomType.Entrance);
    }
#endif
}
