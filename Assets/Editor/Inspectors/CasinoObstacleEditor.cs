using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CasinoObstacle)),CanEditMultipleObjects]
public sealed class CasinoObstacleEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Use Box Collider > Edit Collider to adjust center and size. Child colliders support compound obstacles. Turn off projectile blocking to create low obstacles.",MessageType.Info);
        DrawDefaultInspector();
        if(GUILayout.Button("Fit Box Collider To Visuals"))
            foreach(CasinoObstacle obstacle in targets)
            {
                Undo.RecordObject(obstacle.GetComponent<BoxCollider>(),"Fit Obstacle Collider");obstacle.FitBox();
                PrefabUtility.RecordPrefabInstancePropertyModifications(obstacle.GetComponent<BoxCollider>());
                EditorUtility.SetDirty(obstacle.GetComponent<BoxCollider>());
            }
    }
    [MenuItem("GameObject/Nine Lives/Obstacle Box",false,10)]
    static void CreateObstacle(MenuCommand menu)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Obstacle Box";
        GameObjectUtility.SetParentAndAlign(go,menu.context as GameObject);
        go.AddComponent<CasinoObstacle>();Undo.RegisterCreatedObjectUndo(go,"Create Obstacle");Selection.activeGameObject=go;
    }
}
