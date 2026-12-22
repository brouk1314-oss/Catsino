using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CasinoRoomSizeTools
{
 public static void Adapt(CasinoRoomWorkshop w,CasinoRoomLayout.SizePreset preset)
 {
  if(!w||!w.room)return;
  var room=w.room;float old=room.SizeFactor;
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
  Undo.RegisterFullObjectHierarchyUndo(room.gameObject,"适配房间尺寸");
  room.sizePreset=preset;float f=room.SizeFactor,ratio=f/old;
  foreach(Transform child in room.transform){var p=child.localPosition;p.x*=ratio;p.z*=ratio;child.localPosition=p;var s=child.localScale;s.x*=ratio;s.z*=ratio;child.localScale=s;}
  var shell=room.GetComponent<CasinoRoomShell>();
  if(shell)foreach(var side in shell.sides)
  {
   if(side==null||!side.wall)continue;bool horizontal=side.direction.y!=0;
   float length=(horizontal?34:24)*f,segment=(length-4.5f)*.5f;
   foreach(Transform t in side.wall)
   {
    if(!t.GetComponent<MeshFilter>())continue;
    bool cap=side.closedCap==t.gameObject;
    var center=new Vector3(side.direction.x*17*f,.5f,side.direction.y*12*f);
    if(!cap){var local=room.transform.InverseTransformPoint(t.position);float sign=Mathf.Sign(horizontal?local.x:local.z);center+=(horizontal?Vector3.right:Vector3.forward)*sign*(2.25f+segment*.5f);}
    t.position=room.transform.TransformPoint(center);
    var size=horizontal?new Vector3(cap?4.5f:segment,1,.45f):new Vector3(.45f,1,cap?4.5f:segment);
    var scale=t.parent.lossyScale;t.localScale=new Vector3(size.x/scale.x,size.y/scale.y,size.z/scale.z);
   }
  }
  Undo.CollapseUndoOperations(group);EditorSceneManager.MarkSceneDirty(room.gameObject.scene);
 }
}