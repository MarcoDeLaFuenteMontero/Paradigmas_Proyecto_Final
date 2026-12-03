using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class MainDoorFeatureSetup
{
    static readonly BindingFlags Fields=BindingFlags.NonPublic|BindingFlags.Instance;
    static string ReportPath => Path.GetFullPath("Temp/MainDoorFeatureResult.json");
    [Serializable] public class Report { public string status; public string message; public string[] checks; }
    public static void ReportResult(string status,string message,params string[] checks)
    {
        Directory.CreateDirectory("Temp");File.WriteAllText(ReportPath,JsonUtility.ToJson(new Report{status=status,message=message,checks=checks},true));
    }
    static void Set(object o,string n,object v){o.GetType().GetField(n,Fields).SetValue(o,v);}
    static Transform Group(string n,Transform parent){var g=new GameObject(n);g.transform.SetParent(parent,false);return g.transform;}
    static Material Mat(string n){return AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CasaEstilo/Materiales/"+n+".mat");}
    static GameObject Box(string n,Transform parent,Vector3 pos,Vector3 size,Material m,bool solid=true)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent,true);g.transform.position=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;g.layer=0;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static void Part(string n,Transform p,Vector3 pos,Vector3 size,Material m,PrimitiveType primitive=PrimitiveType.Cube,Vector3? rotation=null)
    {
        var g=GameObject.CreatePrimitive(primitive);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=size;if(rotation.HasValue)g.transform.localRotation=Quaternion.Euler(rotation.Value);g.GetComponent<Renderer>().sharedMaterial=m;g.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.layer=2;
    }
    [MenuItem("Tools/House/Install main door key sequence")]
    public static void Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before installation");
        var door=GameObject.Find("Casa/Bajo/08_Recibidor_Puerta_Principal/Puerta_Principal_Ornamentada_Sin_Funcionalidad")??GameObject.Find("Casa/Bajo/08_Recibidor_Puerta_Principal/Puerta_Principal_Con_Llave");
        if(door==null)throw new InvalidOperationException("The Casa scene must be open");
        if(door.GetComponent<MainDoorKeyExit>()!=null){ReportResult("installed","Main-door feature already installed");return;}
        var wrongChair=GameObject.Find("Casa/Segundo/04_Sala_Oculta_Lectura/Muebles_Fijos/Sillon_Lectura_B");if(wrongChair!=null)UnityEngine.Object.DestroyImmediate(wrongChair);
        var frame=door.transform;door.name="Puerta_Principal_Con_Llave";var leaves=frame.Cast<Transform>().Where(t=>t.name=="Hoja_Principal"||t.name.StartsWith("Panel_")||t.name=="Tirador_Dorado"||t.name=="Cerradura_Decorativa").ToArray();
        var left=Group("Bisagra_Hoja_Izquierda",frame);left.localPosition=new Vector3(-1.72f,0,0);var right=Group("Bisagra_Hoja_Derecha",frame);right.localPosition=new Vector3(1.72f,0,0);
        foreach(var t in leaves){bool isLeft=frame.InverseTransformPoint(t.position).x<0;t.SetParent(isLeft?left:right,true);}
        var lockPoint=Group("Punto_Cerradura",frame);lockPoint.localPosition=new Vector3(.22f,1.48f,.35f);
        var transom=Box("Travesano_Superior_Fijo",frame,frame.TransformPoint(new Vector3(0,4.225f,0)),new Vector3(3.6f,.25f,.22f),Mat("MaderaClara"));transom.transform.rotation=frame.rotation;
        // The facade used to be completely solid behind the decorative leaves.
        var foyer=frame.parent;foreach(var t in foyer.Cast<Transform>().Where(t=>t.name=="Fachada_Cerrada"||t.name.StartsWith("Fachada_Cerrada_")).ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        var facade=Group("Fachada_Con_Paso_Exterior",foyer);float cx=frame.position.x,z=frame.position.z-.25f;
        Box("Lateral_Izquierdo",facade,new Vector3(cx-3.4f,8.75f,z),new Vector3(3.2f,5.5f,.25f),Mat("Salmon"));Box("Lateral_Derecho",facade,new Vector3(cx+3.4f,8.75f,z),new Vector3(3.2f,5.5f,.25f),Mat("Salmon"));Box("Dintel_Exterior",facade,new Vector3(cx,10.925f,z),new Vector3(3.6f,1.15f,.25f),Mat("Salmon"));
        foreach(float side in new[]{-1f,1f}){Box("Friso_Fachada",facade,new Vector3(cx+side*3.4f,6.55f,z),new Vector3(3.2f,1.1f,.31f),Mat("Crema"));Box("Moldura_Fachada",facade,new Vector3(cx+side*3.4f,7.15f,z),new Vector3(3.2f,.08f,.36f),Mat("Moldura"));Box("Zocalo_Fachada",facade,new Vector3(cx+side*3.4f,6.09f,z),new Vector3(3.2f,.18f,.39f),Mat("MaderaClara"));}
        var exterior=Group("Exterior_Puerta_Principal",GameObject.Find("Casa").transform);Box("Suelo_Patio_Exterior",exterior,new Vector3(cx,5.85f,z-5.8f),new Vector3(16,.3f,12),Mat("Baldosa"));
        Box("Borde_Patio_Izq",exterior,new Vector3(cx-7.9f,6.2f,z-5.8f),new Vector3(.2f,.4f,12),Mat("Madera"));Box("Borde_Patio_Der",exterior,new Vector3(cx+7.9f,6.2f,z-5.8f),new Vector3(.2f,.4f,12),Mat("Madera"));Box("Borde_Patio_Fondo",exterior,new Vector3(cx,6.2f,z-11.7f),new Vector3(16,.4f,.2f),Mat("Madera"));

        const string assets="Assets/Art/CasaPuertaFinal";if(!AssetDatabase.IsValidFolder(assets))AssetDatabase.CreateFolder("Assets/Art","CasaPuertaFinal");var skin=new Material(Mat("Marfil"));skin.color=new Color(.72f,.46f,.29f);skin.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(skin,assets+"/Piel_Mano.mat");var sleeve=new Material(Mat("Azul"));sleeve.color=new Color(.065f,.11f,.15f);AssetDatabase.CreateAsset(sleeve,assets+"/Manga.mat");
        var camera=Camera.main;var hand=Group("Mano_Animacion_Llave",camera.transform);
        Part("Manga",hand,new Vector3(0,-.015f,-.16f),new Vector3(.09f,.07f,.20f),sleeve);
        Part("Antebrazo",hand,new Vector3(0,0,-.045f),new Vector3(.068f,.08f,.068f),skin,PrimitiveType.Capsule,new Vector3(90,0,0));
        Part("Palma",hand,new Vector3(0,0,.055f),new Vector3(.105f,.035f,.12f),skin);
        foreach(float x in new[]{-.0375f,-.0125f,.0125f,.0375f}){Part("Dedo",hand,new Vector3(x,-.004f,.13f),new Vector3(.022f,.038f,.022f),skin,PrimitiveType.Capsule,new Vector3(90,0,0));Part("Punta_Dedo",hand,new Vector3(x,-.017f,.17f),new Vector3(.022f,.021f,.022f),skin,PrimitiveType.Capsule,new Vector3(38,0,0));}
        Part("Pulgar",hand,new Vector3(.065f,-.006f,.075f),new Vector3(.028f,.04f,.028f),skin,PrimitiveType.Capsule,new Vector3(60,0,-40));
        var handKey=Group("Llave_En_Mano",hand);handKey.localPosition=new Vector3(.035f,.015f,.20f);handKey.localRotation=Quaternion.Euler(0,-90,0);handKey.localScale=Vector3.one*.32f;
        var key=GameObject.Find("Casa/Segundo/04_Sala_Oculta_Lectura/Llave_Salida_Casa").transform;
        foreach(var mf in key.GetComponentsInChildren<MeshFilter>(true)){var g=new GameObject(mf.name);g.transform.SetParent(handKey,false);g.transform.localPosition=key.InverseTransformPoint(mf.transform.position);g.transform.localRotation=Quaternion.Inverse(key.rotation)*mf.transform.rotation;g.transform.localScale=mf.transform.lossyScale;g.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterials=mf.GetComponent<MeshRenderer>().sharedMaterials;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;g.layer=2;}
        hand.gameObject.SetActive(false);
        var hud=GameObject.Find("HUD_Jugador").transform;var messageObject=new GameObject("Mensaje_Puerta_Principal",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text),typeof(Shadow));messageObject.transform.SetParent(hud,false);var rect=messageObject.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);rect.pivot=new Vector2(.5f,0);rect.anchoredPosition=new Vector2(0,80);rect.sizeDelta=new Vector2(1100,80);var message=messageObject.GetComponent<Text>();message.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");message.fontSize=26;message.color=Color.white;message.alignment=TextAnchor.MiddleCenter;message.raycastTarget=false;message.text=MainDoorKeyExit.MissingKeyMessage;messageObject.GetComponent<Shadow>().effectColor=Color.black;messageObject.SetActive(false);
        var player=GameObject.FindFirstObjectByType<PlayerKeyInventory>();var feature=door.AddComponent<MainDoorKeyExit>();Set(feature,"inventory",player);Set(feature,"movement",player.GetComponent<PlayerMovement>());Set(feature,"interaction",player.GetComponent<ObjectInteraction>());Set(feature,"controller",player.GetComponent<CharacterController>());Set(feature,"playerCamera",camera);Set(feature,"lockPoint",lockPoint);Set(feature,"leftHinge",left);Set(feature,"rightHinge",right);Set(feature,"hand",hand.gameObject);Set(feature,"handKey",handKey.gameObject);Set(feature,"message",message);Set(feature,"crosshair",hud.Find("Crosshair").gameObject);
        FitDoorSeal(door);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(door.scene);EditorSceneManager.SaveScene(door.scene);ReportResult("installed","Chair removed; keyed door, first-person hand sequence and exterior installed");
    }

    static bool FitDoorSeal(GameObject door)
    {
        var right=door.transform.Find("Bisagra_Hoja_Derecha");if(right==null||right.Find("Tapajuntas_Central")!=null)return false;
        var seal=Box("Tapajuntas_Central",right,door.transform.TransformPoint(new Vector3(0,2.05f,-.13f)),new Vector3(.085f,4.1f,.065f),Mat("MaderaClara"),false);seal.transform.rotation=door.transform.rotation;
        var hole=GameObject.CreatePrimitive(PrimitiveType.Sphere);hole.name="Bocallave";hole.transform.SetParent(right,true);hole.transform.position=door.transform.TransformPoint(new Vector3(.22f,1.48f,.355f));hole.transform.rotation=door.transform.rotation;hole.transform.localScale=new Vector3(.035f,.055f,.008f);hole.GetComponent<Renderer>().sharedMaterial=Mat("Carbon");UnityEngine.Object.DestroyImmediate(hole.GetComponent<Collider>());return true;
    }

    [InitializeOnLoadMethod] static void ScheduleInstall(){EditorApplication.delayCall+=AutoInstall;}
    static void AutoInstall()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=AutoInstall;return;}
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Casa")return;
        var existing=GameObject.FindFirstObjectByType<MainDoorKeyExit>(FindObjectsInactive.Include);
        if(existing!=null){if(!EditorApplication.isPlaying&&FitDoorSeal(existing.gameObject)){EditorSceneManager.MarkSceneDirty(existing.gameObject.scene);EditorSceneManager.SaveScene(existing.gameObject.scene);BeginValidation();}return;}
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;EditorApplication.delayCall+=AutoInstall;return;}
        try{Apply();BeginValidation();}catch(Exception ex){ReportResult("failed",ex.ToString());Debug.LogException(ex);}
    }

    [MenuItem("Tools/House/Validate main door sequence")]
    public static void BeginValidation()
    {
        SessionState.SetBool("MainDoorPreviewHand",false);SessionState.SetBool("MainDoorPreviewLock",false);
        SessionState.SetInt("MainDoorValidationPhase",1);SessionState.SetFloat("MainDoorValidationStarted",(float)EditorApplication.timeSinceStartup);EditorApplication.update-=ValidationTick;EditorApplication.update+=ValidationTick;
        EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod] static void ResumeValidation(){if(SessionState.GetInt("MainDoorValidationPhase",0)>0)EditorApplication.update+=ValidationTick;}
    static void ValidationTick()
    {
        int phase=SessionState.GetInt("MainDoorValidationPhase",0);if(phase==0){EditorApplication.update-=ValidationTick;return;}
        if(phase==4){if(!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode){SessionState.SetInt("MainDoorValidationPhase",0);EditorApplication.update-=ValidationTick;}return;}
        if(EditorApplication.isCompiling||!EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)return;
        if(Time.frameCount<3){EditorApplication.QueuePlayerLoopUpdate();return;}
        try
        {
            var door=GameObject.FindFirstObjectByType<MainDoorKeyExit>();if(door==null)throw new Exception("Door missing");
            var inventory=GameObject.FindFirstObjectByType<PlayerKeyInventory>();var cc=inventory.GetComponent<CharacterController>();var camera=Camera.main;
            if(phase==1)
            {
                cc.enabled=false;cc.transform.SetPositionAndRotation(door.transform.TransformPoint(new Vector3(0,1.08f,1.75f)),door.transform.rotation*Quaternion.Euler(0,180,0));camera.transform.localPosition=new Vector3(0,.65f,0);camera.transform.LookAt(door.transform.TransformPoint(new Vector3(.22f,1.48f,.35f)));cc.enabled=true;
                door.TryUse();var label=(Text)typeof(MainDoorKeyExit).GetField("message",Fields).GetValue(door);
                if(inventory.HasKey||door.IsAnimating||door.IsOpen||!label.gameObject.activeSelf||label.text!=MainDoorKeyExit.MissingKeyMessage)throw new Exception("Missing-key branch failed");
                SessionState.SetString("MainDoorValidationNoKey","Missing key: exact message shown, door remains locked");
                inventory.RegisterKey();door.TryUse();
                if(!door.IsAnimating||cc.enabled||inventory.GetComponent<PlayerMovement>().enabled||inventory.GetComponent<ObjectInteraction>().enabled)throw new Exception("Controls were not locked during animation");
                SessionState.SetFloat("MainDoorValidationStarted",(float)EditorApplication.timeSinceStartup);SessionState.SetInt("MainDoorValidationPhase",2);
            }
            else if(phase==2)
            {
                float previewTime=(float)EditorApplication.timeSinceStartup-SessionState.GetFloat("MainDoorValidationStarted",0);
                if(previewTime>1.55f&&!SessionState.GetBool("MainDoorPreviewHand",false)){CapturePreview("MainDoor_Hand_Key.png");SessionState.SetBool("MainDoorPreviewHand",true);}
                if(previewTime>3.2f&&!SessionState.GetBool("MainDoorPreviewLock",false)){CapturePreview("MainDoor_Key_In_Lock.png");SessionState.SetBool("MainDoorPreviewLock",true);}
                if(EditorApplication.timeSinceStartup-SessionState.GetFloat("MainDoorValidationStarted",0)>20)throw new Exception("Animation did not finish");
                if(!door.IsOpen){EditorApplication.QueuePlayerLoopUpdate();return;}
                if(door.IsAnimating||!cc.enabled||!inventory.GetComponent<PlayerMovement>().enabled||!inventory.GetComponent<ObjectInteraction>().enabled)throw new Exception("Controls did not return");
                CapturePreview("MainDoor_Open_Exterior.png");
                var hand=(GameObject)typeof(MainDoorKeyExit).GetField("hand",Fields).GetValue(door);if(hand.activeSelf)throw new Exception("Hand remains visible after opening");
                Physics.SyncTransforms();for(int i=0;i<150;i++)cc.Move(-door.transform.forward*(4f/60)+Vector3.down*(2f/60));
                if(door.transform.InverseTransformPoint(cc.transform.position).z>-3)throw new Exception("The facade or leaves still block the exterior");
                ReportResult("validated","Main-door functional validation passed",SessionState.GetString("MainDoorValidationNoKey",""),"Key: cinematic locks input, completes and restores controls","Hand hidden after sequence; both leaves opened","CharacterController walked through doorway onto exterior patio","Misplaced reading chair removed");
                SessionState.SetInt("MainDoorValidationPhase",4);EditorApplication.isPlaying=false;
            }
            EditorApplication.QueuePlayerLoopUpdate();
        }
        catch(Exception ex){ReportResult("validation_failed",ex.ToString());SessionState.SetInt("MainDoorValidationPhase",4);EditorApplication.isPlaying=false;Debug.LogException(ex);}
    }
    static void CapturePreview(string name)
    {
        Directory.CreateDirectory("Captures");var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
        try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,960,540),0,0);pixels.Apply();File.WriteAllBytes(Path.Combine("Captures",name),pixels.EncodeToPNG());}
        finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(pixels);}
    }
}
