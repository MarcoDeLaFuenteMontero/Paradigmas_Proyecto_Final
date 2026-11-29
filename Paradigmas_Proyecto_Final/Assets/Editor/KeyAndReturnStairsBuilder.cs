using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class KeyAndReturnStairsBuilder
{
    static void Set(object o,string n,object v){o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);}
    static Transform Group(string n,Transform p){var g=new GameObject(n);g.transform.SetParent(p,false);return g.transform;}
    static GameObject Box(string n,Transform p,Vector3 c,Vector3 size,Material m,bool solid=true){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,true);g.transform.position=c;g.transform.localScale=size;g.layer=0;g.GetComponent<Renderer>().sharedMaterial=m;if(!solid)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
    static RectTransform UI(string name,Transform parent,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
    static Mesh Ring()
    {
        const int segments=32,tube=8;var v=new Vector3[(segments+1)*(tube+1)];var t=new int[segments*tube*6];int k=0;
        for(int i=0;i<=segments;i++)for(int j=0;j<=tube;j++){float a=i*2*Mathf.PI/segments,b=j*2*Mathf.PI/tube;float r=.105f+.022f*Mathf.Cos(b);v[i*(tube+1)+j]=new Vector3(-.18f+r*Mathf.Cos(a),.022f*Mathf.Sin(b),r*Mathf.Sin(a));}
        for(int i=0;i<segments;i++)for(int j=0;j<tube;j++){int a=i*(tube+1)+j,b=a+tube+1;t[k++]=a;t[k++]=a+1;t[k++]=b;t[k++]=a+1;t[k++]=b+1;t[k++]=b;}
        var mesh=new Mesh();mesh.name="Aro_Llave";mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,"Assets/Art/CasaLlave/Aro_Llave.asset");return mesh;
    }
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
        var room=GameObject.Find("Casa/Segundo/04_Sala_Oculta_Lectura");if(room.transform.Find("Llave_Salida_Casa")!=null)throw new Exception("Already built");
        if(!AssetDatabase.IsValidFolder("Assets/Art/CasaLlave"))AssetDatabase.CreateFolder("Assets/Art","CasaLlave");
        var gold=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CasaEstilo/Materiales/Moldura.mat"));gold.name="Llave_Dorada";gold.color=new Color(1,.72f,.08f);gold.SetFloat("_Metallic",.65f);gold.SetFloat("_Smoothness",.6f);gold.EnableKeyword("_EMISSION");gold.SetColor("_EmissionColor",new Color(.1f,.05f,.005f));AssetDatabase.CreateAsset(gold,"Assets/Art/CasaLlave/Llave_Dorada.mat");
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CasaEstilo/Materiales/MaderaClara.mat");
        var stairs=Group("Escalera_Regreso_Tras_Llave",room.transform);
        // Lower flight stays below the ceiling until reaching the existing shower opening.
        for(int i=0;i<16;i++){float rise=(i+1)*.15f;Box("Tramo_Inferior_"+(i+1),stairs,new Vector3(40.7f,12.5f+rise*.5f,6.5f+(i+.5f)*5.9f/16),new Vector3(1,rise,5.9f/16+.004f),wood);}
        for(int i=0;i<10;i++)Box("Tramo_Hueco_Subida_"+(i+1),stairs,new Vector3(40.7f,14.9f+(i+1)*.155f-.09f,12.4f+(i+.5f)*.16f),new Vector3(1,.18f,.164f),wood);
        Box("Rellano_Giro",stairs,new Vector3(40,16.36f,14.25f),new Vector3(2.4f,.18f,.5f),wood);
        for(int i=0;i<10;i++)Box("Tramo_Hueco_Vuelta_"+(i+1),stairs,new Vector3(39.3f,16.45f+(i+1)*.155f-.09f,14-(i+.5f)*.16f),new Vector3(1,.18f,.164f),wood);
        stairs.gameObject.SetActive(false);
        // Clear the narrow side used by the new lower stair flight.
        var props=room.transform.Find("Muebles_Fijos");props.Find("Sillon_Lectura_B").position+=new Vector3(-3.25f,0,.3f);props.Find("Lampara_Pie_Lectura").position+=new Vector3(-3.65f,0,1.4f);

        var key=Group("Llave_Salida_Casa",room.transform);key.position=new Vector3(39.15f,13.07f,8.6f);
        var ring=new GameObject("Aro");ring.transform.SetParent(key,false);ring.AddComponent<MeshFilter>().sharedMesh=Ring();ring.AddComponent<MeshRenderer>().sharedMaterial=gold;
        Box("Varilla",key,key.position+new Vector3(.12f,0,0),new Vector3(.4f,.05f,.06f),gold,false);
        foreach(float x in new[]{.23f,.31f})Box("Diente",key,key.position+new Vector3(x,0,-.075f),new Vector3(.045f,.05f,.12f),gold,false);
        key.rotation=Quaternion.Euler(0,25,0);var col=key.gameObject.AddComponent<BoxCollider>();col.center=new Vector3(.005f,0,-.025f);col.size=new Vector3(.7f,.09f,.32f);var pickup=key.gameObject.AddComponent<HouseKeyPickup>();Set(pickup,"returnStairs",stairs.gameObject);
        var light=new GameObject("Luz_Llave");light.transform.SetParent(key,false);light.transform.localPosition=Vector3.up*.6f;var glow=light.AddComponent<Light>();glow.type=LightType.Point;glow.range=2;glow.intensity=.7f;glow.color=new Color(1,.8f,.35f);glow.shadows=LightShadows.None;

        var canvas=GameObject.Find("HUD_Jugador").transform;
        var panel=UI("Inventory_Llave",canvas,Vector2.one,Vector2.one,new Vector2(-24,-18),new Vector2(180,130));
        var title=UI("Inventory_Titulo",panel,Vector2.one,Vector2.one,Vector2.zero,new Vector2(180,32));var label=title.gameObject.AddComponent<Text>();label.text="Inventory";label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=24;label.color=Color.white;label.alignment=TextAnchor.MiddleRight;label.raycastTarget=false;
        var slot=UI("Casilla_Llave",panel,Vector2.one,Vector2.one,new Vector2(0,-40),new Vector2(80,80));var bg=slot.gameObject.AddComponent<Image>();bg.color=new Color(.055f,.07f,.09f,.92f);bg.raycastTarget=false;var outline=slot.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.88f,.73f,.39f,1);outline.effectDistance=new Vector2(2,-2);
        var icon=UI("Icono_Llave",slot,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(62,62));var graphic=icon.gameObject.AddComponent<KeyInventoryIcon>();graphic.color=new Color(1,.77f,.2f);graphic.raycastTarget=false;
        panel.gameObject.SetActive(false);
        var player=GameObject.FindFirstObjectByType<ObjectInteraction>().gameObject;var inventory=player.AddComponent<PlayerKeyInventory>();Set(inventory,"playerCamera",Camera.main);Set(inventory,"inventoryPanel",panel.gameObject);
        var cc=player.GetComponent<CharacterController>();bool enabled=cc.enabled;cc.enabled=false;player.transform.SetPositionAndRotation(new Vector3(24,19.08f,10),Quaternion.Euler(0,90,0));Camera.main.transform.localPosition=new Vector3(0,.65f,0);Camera.main.transform.localRotation=Quaternion.identity;cc.enabled=enabled;
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(room.scene);EditorSceneManager.SaveScene(room.scene);return "Attic spawn, click-to-collect key, top-right Inventory slot and hidden return staircase built.";
    }
}
