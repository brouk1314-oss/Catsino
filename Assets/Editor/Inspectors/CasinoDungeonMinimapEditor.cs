using UnityEditor;

[CustomEditor(typeof(CasinoDungeonMinimap))]
sealed class CasinoDungeonMinimapEditor : Editor
{
    public override void OnInspectorGUI()=>DrawDefaultInspector();
}

[CustomEditor(typeof(CasinoRouteRoomIcon))]
sealed class CasinoRouteRoomIconEditor : Editor
{
    public override void OnInspectorGUI()=>DrawDefaultInspector();
}
