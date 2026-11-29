using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerSpawnCommand
{
    [Serializable] private class Request { public string id; public Vector3 position; public float yaw; }
    static double nextCheck;
    static PlayerSpawnCommand(){EditorApplication.update+=ApplyPending;}
    static void ApplyPending()
    {
        if(EditorApplication.timeSinceStartup<nextCheck)return;nextCheck=EditorApplication.timeSinceStartup+.5;
        const string request="Temp/PlayerSpawnRequest.json",result="Temp/PlayerSpawnResult.json";
        if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Casa")return;
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        try
        {
            var data=JsonUtility.FromJson<Request>(File.ReadAllText(request));var cc=UnityEngine.Object.FindFirstObjectByType<CharacterController>();bool wasEnabled=cc.enabled;cc.enabled=false;cc.transform.SetPositionAndRotation(data.position,Quaternion.Euler(0,data.yaw,0));Camera.main.transform.localPosition=new Vector3(0,.65f,0);Camera.main.transform.localRotation=Quaternion.identity;cc.enabled=wasEnabled;Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(cc.gameObject.scene);EditorSceneManager.SaveScene(cc.gameObject.scene);File.WriteAllText(result,"Saved "+data.id+": "+cc.transform.position);
        }
        catch(Exception ex){File.WriteAllText(result,ex.ToString());Debug.LogException(ex);}
        File.Delete(request);
    }
}
