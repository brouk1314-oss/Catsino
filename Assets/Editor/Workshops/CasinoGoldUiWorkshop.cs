using UnityEditor;
public static class CasinoGoldUiWorkshop
{
    public const string PrefabPath=CasinoUiWorkshopEditor.GoldPath;
    public const string ScenePath=CasinoUiWorkshopEditor.ScenePath;
    public static string Install()=>CasinoUiWorkshopEditor.Install();
    
    public static void Open()=>CasinoUiWorkshopEditor.Open();
}
