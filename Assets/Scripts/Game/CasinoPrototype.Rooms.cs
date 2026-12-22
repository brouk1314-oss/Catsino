using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    readonly List<CasinoRoomLayout> roomPool = new List<CasinoRoomLayout>();
    readonly List<CasinoRoomLayout> remainingRooms = new List<CasinoRoomLayout>();
    readonly List<Vector3> roomSpawnPositions = new List<Vector3>();
    CasinoRoomLayout lastRoom;
    string currentRoomName;
    int gymRoom;

    void LoadRoomPool()
    {
        roomPool.Clear();
        if (art && art.roomLayouts != null)
            foreach (CasinoRoomLayout layout in art.roomLayouts)
                if (layout && !roomPool.Contains(layout)) roomPool.Add(layout);
        if (roomPool.Count == 0)
            foreach (GameObject prefab in Resources.LoadAll<GameObject>(CasinoRoomLayout.PoolPath))
                if (prefab.TryGetComponent(out CasinoRoomLayout layout)) roomPool.Add(layout);
        roomPool.Sort((a, b) => StringComparer.Ordinal.Compare(a.gameObject.name, b.gameObject.name));
    }

    void ResetRoomDraw()
    {
        remainingRooms.Clear();
        lastRoom = null;
    }

    CasinoRoomLayout DrawRoom()
    {
        if (gym && gymRoom > 0 && gymRoom <= roomPool.Count) return roomPool[gymRoom - 1];
        if (remainingRooms.Count == 0)
        {
            remainingRooms.AddRange(roomPool);
            Shuffle(remainingRooms);
            int end = remainingRooms.Count - 1;
            if (end > 0 && remainingRooms[end] == lastRoom)
            {
                int index = Random.Range(0, end);
                (remainingRooms[index], remainingRooms[end]) = (remainingRooms[end], remainingRooms[index]);
            }
        }
        if (remainingRooms.Count == 0) return null;
        int last = remainingRooms.Count - 1;
        lastRoom = remainingRooms[last];
        remainingRooms.RemoveAt(last);
        return lastRoom;
    }

    Vector3 CreateRoom(bool isBoss)
    {
        roomSpawnPositions.Clear();
        currentRoomName = T(isBoss ? "room.boss" : "room.lobby");
        Vector3 defaultSpawn = new Vector3(0, 0, -3);
        if (isBoss) return defaultSpawn;
        CasinoRoomLayout prefab = DrawRoom();
        if (!prefab) return defaultSpawn;

        CasinoRoomLayout room = Instantiate(prefab, actors, false);
        room.name = room.DisplayName;
        var shell = room.GetComponent<CasinoRoomShell>();
        if (shell) shell.OpenAllDoors();
        currentRoomName = room.DisplayName;
        if (room.enemySpawns != null)
        {
            foreach (Transform point in room.enemySpawns)
                if (point) roomSpawnPositions.Add(Clamp(point.position));
            if (!gym) Shuffle(roomSpawnPositions);
        }
        return room.playerSpawn ? Clamp(room.playerSpawn.position) : defaultSpawn;
    }

    Vector3 EnemySpawn(int index, int count)
    {
        if (index < roomSpawnPositions.Count) return roomSpawnPositions[index];
        return CombatCenter + new Vector3(Mathf.Lerp(-7, 7, (float)index / Mathf.Max(1, count - 1)), 0, Random.Range(1f, 5f));
    }

    static void Shuffle<T>(List<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
