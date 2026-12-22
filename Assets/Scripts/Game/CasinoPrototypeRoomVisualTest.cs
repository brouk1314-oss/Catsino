public sealed partial class CasinoPrototype
{
    CasinoRoomVisualTest roomVisualTest;
    bool roomTestCanvasVisible;
    void StartRoomVisualTest()
    {
        var prefab=UnityEngine.Resources.Load<CasinoRoomVisualTest>("CasinoRoomVisualTest");
        if(!prefab||roomPool.Count==0)return;
        roomTestCanvasVisible=choiceCanvas.gameObject.activeSelf;
        choiceCanvas.gameObject.SetActive(false);
        roomVisualTest=Instantiate(prefab);
        roomVisualTest.Initialize(roomPool.ToArray(),view,EndRoomVisualTest);
        roomVisualTest.ConfigureApply(ReplaceCurrentRoomStyle,CanReplaceRoomStyle());
    }
    void EndRoomVisualTest()
    {
        roomVisualTest=null;
        if(choiceCanvas)choiceCanvas.gameObject.SetActive(roomTestCanvasVisible);
    }

    int RoomStyleTarget()
    {
        if(dungeon==null||!cat)return -1;
        if(dungeonCombatRoom>=0&&phase==Phase.Fight)return dungeonCombatRoom;
        for(int i=0;i<dungeon.rooms.Count;i++)
            if(dungeon.rooms[i].bounds.Contains(new UnityEngine.Vector2(cat.position.x,cat.position.z)))return i;
        return -1;
    }
    bool CanReplaceRoomStyle()
    {
        if(dungeon!=null)return RoomStyleTarget()>=0;
        return actors&&actors.GetComponentInChildren<CasinoRoomLayout>();
    }
    string ReplaceCurrentRoomStyle(CasinoRoomLayout template)
    {
        if(!template)return "No room style selected.";
        if(dungeon==null)
        {
            var previous=actors?actors.GetComponentInChildren<CasinoRoomLayout>():null;
            if(!previous)return "Enter a game room first.";
            var layout=Instantiate(template,previous.transform.parent,false);
            layout.transform.localPosition=previous.transform.localPosition;
            layout.transform.localRotation=previous.transform.localRotation;
            layout.transform.localScale=previous.transform.localScale;
            var shell=layout.GetComponent<CasinoRoomShell>();if(shell)shell.OpenAllDoors();
            previous.gameObject.SetActive(false);Destroy(previous.gameObject);
            currentRoomName=template.DisplayName;
            return "Applied: "+template.DisplayName;
        }
        int index=RoomStyleTarget();if(index<0)return "Move inside a room first.";
        var room=dungeon.rooms[index];
        var root=actors.Find("Generated Dungeon - Rooms and Corridors");
        var group=root?root.Find(index+" - "+room.kind):null;
        if(!group)return "Current room visual root is unavailable.";
        var visual=new UnityEngine.GameObject("Room Style Override").transform;visual.SetParent(group,false);
        var replacement=Instantiate(template,visual,false);replacement.transform.position=room.Center;
        replacement.transform.localScale=new UnityEngine.Vector3(room.bounds.width/34,1,room.bounds.height/24);
        var authored=replacement.GetComponent<CasinoRoomShell>();
        if(!authored||!authored.HasFloor)
            DungeonArtBox("Room Floor",room.Center+UnityEngine.Vector3.down*.18f,new UnityEngine.Vector3(room.bounds.width,.3f,room.bounds.height),dungeonSettings.floor,visual);
        foreach(var direction in new[]{UnityEngine.Vector2Int.up,UnityEngine.Vector2Int.down,UnityEngine.Vector2Int.left,UnityEngine.Vector2Int.right})
        {
            bool opening=dungeon.links.Exists(l=>(l.a==index&&dungeon.rooms[l.b].cell-room.cell==direction)||(l.b==index&&dungeon.rooms[l.a].cell-room.cell==direction));
            if(authored&&authored.FindSide(direction)!=null){authored.SetConnected(direction,opening);continue;}
            bool horizontal=direction.y!=0;
            float length=horizontal?room.bounds.width:room.bounds.height;
            var center=room.Center+new UnityEngine.Vector3(direction.x*room.bounds.width*.5f,0,direction.y*room.bounds.height*.5f);
            float gap=opening?dungeonSettings.corridorWidth:0;
            if(!opening)Wall(center,length,horizontal,visual);
            else
            {
                float segment=(length-gap)*.5f;var axis=horizontal?UnityEngine.Vector3.right:UnityEngine.Vector3.forward;
                Wall(center-axis*(gap*.5f+segment*.5f),segment,horizontal,visual);
                Wall(center+axis*(gap*.5f+segment*.5f),segment,horizontal,visual);
            }
        }
        foreach(UnityEngine.Transform child in group)
            if(child!=visual&&(child.GetComponent<CasinoRoomLayout>()||child.name=="Room Floor"||child.name=="Wall"||child.name=="Room Style Override"))
            {child.gameObject.SetActive(false);Destroy(child.gameObject);}
        currentRoomName=template.DisplayName;
        return "Applied to current room: "+template.DisplayName;
    }
}
