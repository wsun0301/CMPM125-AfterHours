using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AfterHours.Editor
{
    public static class AfterHoursSceneBuilder
    {
        const string Root="Assets/AfterHours", ScenePath=Root+"/Scenes/AfterHours.unity", Materials=Root+"/Materials";
        [MenuItem("After Hours/Generate Cinematic Scene")]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); Debug.Log("After Hours: opened existing scene without overwriting."); return; }
            if (Shader.Find("Universal Render Pipeline/Lit")==null) { Debug.LogError("URP Lit shader missing. Check package import."); return; }
            Folder("Scenes"); Folder("Materials");
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Build(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) { Debug.LogError("After Hours scene could not be saved."); return; }
            AssetDatabase.SaveAssets(); Debug.Log("After Hours Phase 1 generated. Press Play to preview. SampleScene remains unchanged.");
        }
        static void Folder(string name) { if (!AssetDatabase.IsValidFolder(Root+"/"+name)) AssetDatabase.CreateFolder(Root,name); }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color c); return c; }
        static Material Lit(string name,Color color,float smooth=.25f,float metal=0,float emission=0)
        {
            string p=Materials+"/"+name+".mat"; Material m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m!=null) return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",smooth); m.SetFloat("_Metallic",metal);
            if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;}
            AssetDatabase.CreateAsset(m,p); return m;
        }
        static Material Existing(string name,Material fallback)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/"+name+".mat")??fallback;
        static Material Glass()
        {
            Material m=Lit("AH_Glass",new Color(.30f,.52f,.66f,.17f),.9f);
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
            m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;m.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(m);return m;
        }
        static Transform Group(string name,Transform parent=null){var t=new GameObject(name).transform;if(parent!=null)t.SetParent(parent,false);return t;}
        static GameObject Box(Transform parent,string name,Vector3 p,Vector3 size,Material m,bool bake=true)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=m;if(bake)GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.ContributeGI);return g;
        }
        static Light Point(Transform parent,string name,Vector3 p,Color color,float power,float range)
        {
            var t=Group(name,parent);t.localPosition=p;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=power;l.range=range;l.lightmapBakeType=LightmapBakeType.Realtime;l.shadows=LightShadows.None;return l;
        }
        static void Sign(Transform parent,string name,string words,Vector3 p,float size,Color color)
        {
            var t=Group(name,parent);t.localPosition=p;var label=t.gameObject.AddComponent<TextMesh>();
            Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");if(font!=null){label.font=font;t.GetComponent<MeshRenderer>().sharedMaterial=font.material;}
            label.text=words;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.fontSize=80;label.characterSize=size;label.color=color;
        }
        static bool BoundsOf(GameObject go,out Bounds b)
        {
            b=new Bounds();bool found=false;foreach(var r in go.GetComponentsInChildren<Renderer>()){if(!r.enabled||!r.gameObject.activeInHierarchy)continue;if(!found){b=r.bounds;found=true;}else b.Encapsulate(r.bounds);}return found;
        }
        static void Model(Transform parent,string path,string name,Vector3 floorCenter,float yaw,Vector3 maxSize)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(asset==null){Debug.LogWarning("After Hours missing imported model: "+path+". Check Git LFS and importer.");return;}
            var go=PrefabUtility.InstantiatePrefab(asset,parent) as GameObject;if(go==null)go=Object.Instantiate(asset,parent);go.name=name;go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(var l in go.GetComponentsInChildren<Light>(true))l.enabled=false;foreach(var c in go.GetComponentsInChildren<Camera>(true))c.enabled=false;foreach(var a in go.GetComponentsInChildren<AudioListener>(true))a.enabled=false;
            if(!BoundsOf(go,out Bounds b)){Debug.LogWarning("Model has no active renderers: "+path);go.transform.position=floorCenter;return;}
            Vector3 s=b.size;float factor=Mathf.Min(maxSize.x/Mathf.Max(.001f,s.x),maxSize.y/Mathf.Max(.001f,s.y),maxSize.z/Mathf.Max(.001f,s.z));go.transform.localScale*=factor;
            if(BoundsOf(go,out b))go.transform.position+=floorCenter-V(b.center.x,b.min.y,b.center.z);
        }
        static void Build()
        {
            RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=C("52647B")*.45f;RenderSettings.fog=false;
            Material wall=Lit("AH_Charcoal",C("34363C")),concrete=Lit("AH_Concrete",C("414750")),asphalt=Lit("AH_WetAsphalt",C("252E38"),.85f,.15f),wood=Lit("AH_Walnut",C("71503B"),.45f),ceiling=Lit("AH_Ceiling",C("303239")),trim=Lit("AH_BlackMetal",C("1A1D22"),.5f,.3f),acoustic=Existing("M_AcusticWall",wall),floor=Existing("M_DarkFloor",wood),glass=Glass(),amber=Lit("AH_AmberStrip",C("FFC17D"),.5f,0,2),blue=Lit("AH_BlueStrip",C("78B4FF"),.5f,0,2),red=Lit("AH_RecordRed",C("FF343B"),.5f,0,1.5f);
            var env=Group("01 - ENVIRONMENT");var ext=Group("Exterior - Studio Entrance",env);var control=Group("Interior 01 - Control Room",env);var booth=Group("Interior 02 - Recording Booth",env);var partition=Group("Studio Window and Doorway",env);
            // Exterior: street at negative Z; building facade at Z=-4.
            Box(ext,"Wet pavement",V(0,-.13f,-9),V(22,.24f,13),asphalt);
            Box(ext,"Entrance step",V(2.3f,.025f,-4.75f),V(2.4f,.1f,1.4f),concrete);
            Box(ext,"Facade left",V(-1.25f,1.75f,-4),V(5.5f,3.5f,.35f),concrete);
            Box(ext,"Facade right",V(3.55f,1.75f,-4),V(.9f,3.5f,.35f),concrete);
            Box(ext,"Entrance lintel",V(2.3f,2.95f,-4),V(1.6f,1.1f,.35f),concrete);
            Box(ext,"Canopy",V(0,3.35f,-4.85f),V(8.4f,.22f,1.9f),trim);
            Box(ext,"Sign backing",V(-1.05f,2.55f,-4.22f),V(4.3f,.8f,.12f),trim);
            Box(ext,"Sign underline",V(-1.05f,2.2f,-4.31f),V(3.9f,.035f,.05f),amber);
            Sign(ext,"Studio title","A F T E R  H O U R S",V(-1.05f,2.62f,-4.32f),.12f,C("FFE2B3"));
            Sign(ext,"Studio subtitle","R E C O R D I N G   S T U D I O",V(-1.05f,2.39f,-4.32f),.052f,C("CAD2D9"));
            foreach(float x in new[]{-3.5f,3.6f})Box(ext,"Facade light",V(x,2.95f,-4.42f),V(.16f,.09f,.32f),amber);
            Box(ext,"West return",V(-4.25f,1.75f,-1),V(.35f,3.5f,6.3f),concrete);Box(ext,"East return",V(4.25f,1.75f,-1),V(.35f,3.5f,6.3f),concrete);
            Box(ext,"Street curb",V(0,.035f,-11.8f),V(18,.11f,.3f),concrete);
            // Control room: X -4..4, Z -4..4.
            Box(control,"Floor",V(0,-.1f,0),V(8,.2f,8),floor);Box(control,"Ceiling",V(0,3.4f,0),V(8.25f,.2f,8.25f),ceiling);
            foreach(float x in new[]{-4f,4f})Box(control,"Side wall",V(x,1.65f,0),V(.2f,3.3f,8),wall);
            for(int i=0;i<6;i++){float z=-2.9f+i*1.05f;Box(control,"Acoustic panel L "+i,V(-3.84f,1.65f,z),V(.13f,2.2f,.84f),acoustic);Box(control,"Acoustic panel R "+i,V(3.84f,1.65f,z),V(.13f,2.2f,.84f),acoustic);}
            foreach(float x in new[]{-3.55f,3.55f})Box(control,"Ceiling strip",V(x,3.24f,0),V(.07f,.06f,6.8f),amber);
            Box(control,"Desk rug",V(-.8f,.015f,1.5f),V(4.5f,.03f,3.9f),trim);
            Model(control,"Assets/Models/LJAS - DESK.glb","Imported studio desk",V(-.9f,.03f,2.35f),180,V(4.1f,2.1f,2));
            Box(control,"Rear equipment console",V(-2.55f,.65f,-2.65f),V(2,1.3f,.55f),trim);Box(control,"Console walnut top",V(-2.55f,1.32f,-2.65f),V(2.08f,.08f,.62f),wood);
            for(int i=0;i<5;i++)Box(control,"Rack indicator "+i,V(-3.3f+i*.16f,1,-2.35f),V(.05f,.04f,.025f),amber);
            // Glass partition: door opening X 1.7..3.2.
            Box(partition,"Window lower wall",V(-1.1f,.5f,4),V(4.8f,1,.25f),wall);Box(partition,"Window upper wall",V(-1.1f,2.95f,4),V(4.8f,.9f,.25f),wall);
            Box(partition,"Left pier",V(-3.75f,1.65f,4),V(.5f,3.3f,.25f),wall);Box(partition,"Door left pier",V(1.5f,1.65f,4),V(.4f,3.3f,.25f),wall);Box(partition,"Door right pier",V(3.6f,1.65f,4),V(.8f,3.3f,.25f),wall);Box(partition,"Door lintel",V(2.45f,2.85f,4),V(1.5f,.9f,.25f),wall);
            Box(partition,"Studio glass pane",V(-1.1f,1.75f,4),V(4.8f,1.5f,.035f),glass,false);
            for(int i=0;i<2;i++){Box(partition,"Window horizontal frame",V(-1.1f,1+i*1.5f,3.99f),V(4.9f,.075f,.18f),trim);Box(partition,"Window vertical frame",V(-3.5f+i*4.8f,1.75f,3.99f),V(.075f,1.55f,.18f),trim);}
            Box(partition,"Recording sign body",V(2.45f,2.65f,3.82f),V(1.1f,.24f,.1f),trim);Box(partition,"Recording sign indicator",V(2.04f,2.65f,3.75f),V(.07f,.07f,.03f),red);Sign(partition,"Recording sign","ON AIR",V(2.55f,2.65f,3.75f),.08f,C("FF746B"));
            // Door leaves have pivot groups, kept open until animation phase.
            var entry=Group("Entrance Door Pivot",ext);entry.localPosition=V(3.1f,0,-4);entry.localRotation=Quaternion.Euler(0,90,0);Box(entry,"Door leaf",V(-.8f,1.18f,0),V(1.6f,2.36f,.09f),wood,false);Box(entry,"Handle",V(-1.38f,1,-.08f),V(.17f,.045f,.08f),trim,false);
            var door=Group("Booth Door Pivot",partition);door.localPosition=V(3.2f,0,4);door.localRotation=Quaternion.Euler(0,90,0);Box(door,"Door leaf",V(-.75f,1.2f,0),V(1.5f,2.4f,.09f),wood,false);Box(door,"Handle",V(-1.30f,1,-.08f),V(.17f,.045f,.08f),trim,false);
            // Live room: X -4..4, Z 4..10.
            Box(booth,"Floor",V(0,-.1f,7),V(8,.2f,6),floor);Box(booth,"Ceiling",V(0,3.4f,7),V(8.25f,.2f,6.2f),ceiling);
            foreach(float x in new[]{-4f,4f})Box(booth,"Side wall",V(x,1.65f,7),V(.2f,3.3f,6),wall);
            Box(booth,"Back wall",V(0,1.65f,10),V(8,3.3f,.2f),wall);
            for(int i=0;i<7;i++)Box(booth,"Back acoustic panel "+i,V(-3.15f+i*1.05f,1.65f,9.84f),V(.88f,2.35f,.13f),acoustic);
            for(int i=0;i<4;i++){Box(booth,"Left acoustic panel "+i,V(-3.84f,1.65f,4.85f+i*1.1f),V(.13f,2.35f,.90f),acoustic);Box(booth,"Right acoustic panel "+i,V(3.84f,1.65f,4.85f+i*1.1f),V(.13f,2.35f,.90f),acoustic);}
            Box(booth,"Recording rug",V(-1.15f,.02f,7.05f),V(3,.04f,2.9f),trim);
            Model(booth,"Assets/Models/mic_1.fbx","Imported microphone",V(-1.15f,.04f,7.05f),45,V(1.1f,1.8f,1.1f));Model(booth,"Assets/Models/DrumKit10.glb","Imported drum kit",V(1.85f,.03f,8.3f),180,V(3,1.8f,2.7f));
            Box(booth,"Blue back strip",V(0,3.15f,9.72f),V(7.1f,.045f,.07f),blue);Sign(booth,"Booth wall lettering","LIVE ROOM  /  02",V(0,2.9f,9.72f),.09f,C("B6D4F9"));
            // Provisional realtime lighting; the bake and animated changes are Phase 2.
            var lights=Group("02 - LIGHTING (preview)");var moon=Group("Night sky fill",lights).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.transform.rotation=Quaternion.Euler(45,-30,0);moon.color=C("849FC9");moon.intensity=.14f;moon.lightmapBakeType=LightmapBakeType.Realtime;moon.shadows=LightShadows.Soft;
            Point(lights,"Exterior warm",V(0,2.85f,-5.3f),C("FFC58E"),4,7);Point(lights,"Exterior blue",V(-5,3,-8),C("7298D6"),3,10);Point(lights,"Control key",V(-1.3f,2.9f,1.6f),C("FFD1A3"),4,6);Point(lights,"Control fill",V(1.7f,2.8f,-1.9f),C("FFB477"),3,5.5f);Point(lights,"Booth blue key",V(-1.2f,2.9f,7),C("9DBEFF"),4,5.5f);Point(lights,"Booth warm rim",V(2.6f,2.8f,8.6f),C("FFB080"),2.2f,5);
            var camRoot=Group("03 - CINEMATIC PREVIEW");var g=new GameObject("Main Camera");g.tag="MainCamera";g.transform.SetParent(camRoot,false);var cam=g.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("141D2A");cam.fieldOfView=65;cam.nearClipPlane=.05f;cam.farClipPlane=100;g.AddComponent<AudioListener>();g.AddComponent<UniversalAdditionalCameraData>();
            var preview=g.AddComponent<EnvironmentPreview>();preview.shots=new[]{
                new EnvironmentPreview.Shot(V(-5.5f,1.9f,-12),V(-2.1f,1.8f,-8.1f),V(-.5f,2.1f,-4),6),
                new EnvironmentPreview.Shot(V(2.3f,1.65f,-6),V(2.3f,1.65f,-1.5f),V(2.3f,1.6f,2.4f),5),
                new EnvironmentPreview.Shot(V(-2.6f,1.65f,-1.25f),V(.55f,1.65f,-.8f),V(-.85f,1.2f,2.35f),7),
                new EnvironmentPreview.Shot(V(2.45f,1.65f,1.1f),V(2.45f,1.65f,5.6f),V(2.45f,1.6f,8),5),
                new EnvironmentPreview.Shot(V(2.35f,1.75f,5.1f),V(.7f,1.55f,6.1f),V(-1.15f,1.05f,7.05f),7),
                new EnvironmentPreview.Shot(V(-2.4f,1.7f,5.5f),V(-1.95f,1.6f,6.1f),V(1.85f,1,8.3f),5)};
            g.transform.position=preview.shots[0].from;g.transform.rotation=Quaternion.LookRotation(preview.shots[0].target-preview.shots[0].from);Selection.activeGameObject=env.gameObject;
        }
    }
}
