using UnityEditor;
public static class CasinoWorkshopScenePaths
{
    static string Resolve(string guid, string fallback)
    {
        var path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? fallback : path;
    }
    public static string Animation => Resolve("bc5c4f092c7990f4d8a08e205583679e", "Assets/Scenes/Workshop/AnimationWorkshop.unity");
    public static string Breakable => Resolve("5d9cc34db0b81f5498e9424570d3c9b7", "Assets/Scenes/Workshop/BreakableWorkshop.unity");
    public static string Character => Resolve("d1cb622240211154ea83d0e8fc2b01bb", "Assets/Scenes/Workshop/CharacterWorkshop.unity");
    public static string Corridor => Resolve("2970136ea1996154a843bc032b40144e", "Assets/Scenes/Workshop/CorridorWorkshop.unity");
    public static string Door => Resolve("223879b9afa24b44e9ae116c249c9aed", "Assets/Scenes/Workshop/DoorWorkshop.unity");
    public static string Room => Resolve("26aac1b71c41f5d42a697b664216885a", "Assets/Scenes/Workshop/RoomWorkshop.unity");
    public static string UI => Resolve("5e11bbae0863329448534912f869b770", "Assets/Scenes/Workshop/UIWorkshop.unity");
    public static string Wall => Resolve("edad21ee695acbf4fafe894ae93e70d6", "Assets/Scenes/Workshop/WallWorkshop.unity");
    public static string Weapon => Resolve("48eb46c3f24472d479a3f58850712274", "Assets/Scenes/Workshop/WeaponWorkshop.unity");
}
