using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System.Linq;
public static class FullCountAudit {
 public static void Check(){
  int missing=0;
  foreach(var entry in EditorBuildSettings.scenes.Reverse()){
   var scene=EditorSceneManager.OpenScene(entry.path);
   var objects=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
   foreach(var t in objects) if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0){missing++; Debug.LogError("FC Missing "+scene.name+" "+t.name);}
   var cam=objects.Select(t=>t.GetComponent<Camera>()).FirstOrDefault(c=>c&&c.isActiveAndEnabled);
   if(cam){
    var rt=RenderTexture.GetTemporary(640,360,24);
    cam.targetTexture=rt;
    cam.Render();
    cam.targetTexture=null;
    RenderTexture.ReleaseTemporary(rt);
   }
   Debug.Log("FC Scene "+scene.name+" objects "+objects.Length+" camera "+(bool)cam+" pipeline "+RenderPipelineManager.currentPipeline);
  }
  foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"})){
   var obj=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
   if(obj)foreach(var t in obj.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
  }
  Debug.Log("FC Missing total "+missing);
 }
}
