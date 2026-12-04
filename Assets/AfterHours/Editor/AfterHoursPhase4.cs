using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AfterHours.Editor
{
    public static class AfterHoursPhase4
    {
        const string ScenePath = "Assets/AfterHours/Scenes/AfterHours.unity";
        const string MatPath = "Assets/AfterHours/Materials/";
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color c); return c; }
        static bool Ready() => !EditorApplication.isPlaying && SceneManager.GetActiveScene().path == ScenePath;
        static Material Mat(string name, Color color, float smooth = .35f, float emission = 0f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath+name+".mat");
            if(m == null){m = new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,MatPath+name+".mat");}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);
            if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;}
            EditorUtility.SetDirty(m);return m;
        }
        static Transform Group(string name, Transform parent=null)
        {var t=new GameObject(name).transform;if(parent!=null)t.SetParent(parent,false);return t;}
        static void Box(Transform parent,string name,Vector3 p,Vector3 scale,Material mat)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.ContributeGI);
        }
        [MenuItem("After Hours/Apply Phase 4 - Final Polish")]
        public static void Apply()
        {
            if(!Ready()){Debug.LogError("Open AfterHours in Edit Mode first.");return;}
            var film=Object.FindFirstObjectByType<AfterHoursFilm>();var storm=Object.FindFirstObjectByType<StormSequence>();var env=GameObject.Find("01 - ENVIRONMENT");
            if(film==null||storm==null||env==null||film.filmCamera==null){Debug.LogError("Apply Phases 1-3 first.");return;}
            if(GameObject.Find("06 - FINAL POLISH")!=null){Debug.Log("Phase 4 already applied.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var exterior=env.transform.Find("Exterior - Studio Entrance");
            if(exterior==null){Debug.LogError("Exterior group missing.");return;}
            var root=Group("06 - FINAL POLISH");
            var visibility=root.gameObject.AddComponent<ExteriorSignVisibility>();visibility.filmCamera=film.filmCamera;visibility.signs=exterior.GetComponentsInChildren<TextMesh>(true).Select(t=>t.GetComponent<Renderer>()).Where(r=>r!=null).ToArray();
            if(storm.rain!=null){var emission=storm.rain.emission;emission.rateOverTime=1100;var main=storm.rain.main;main.startSize=new ParticleSystem.MinMaxCurve(.012f,.025f);main.startColor=new Color(.68f,.81f,1f,.43f);var r=storm.rain.GetComponent<ParticleSystemRenderer>();r.lengthScale=2.1f;r.velocityScale=.075f;EditorUtility.SetDirty(storm.rain);EditorUtility.SetDirty(r);}
            if(storm.dust!=null){var main=storm.dust.main;main.startSize=new ParticleSystem.MinMaxCurve(.012f,.03f);var emission=storm.dust.emission;emission.rateOverTime=15;EditorUtility.SetDirty(storm.dust);}
            if(storm.bolt!=null){storm.bolt.SetPositions(new[]{V(-3.6f,8.0f,-1.2f),V(-3.9f,6.9f,-1.2f),V(-3.0f,6.25f,-1.2f),V(-3.35f,5.7f,-1.2f),V(-2.55f,5.05f,-1.2f),V(-2.85f,4.55f,-1.2f),V(-2.3f,3.8f,-1.2f)});EditorUtility.SetDirty(storm.bolt);}
            var wood=Mat("AH_P4_Walnut",C("79563F"));var dark=Mat("AH_P4_Trim",C("22272D"));var brass=Mat("AH_P4_Brass",C("B99368"),.55f);var amber=Mat("AH_P4_Amber",C("F9B970"),.4f,1.2f);var fabric=Mat("AH_P4_Rug",C("343E48"),.12f);
            var dressing=Group("Architectural finishing",root);
            // Baseboards, ceiling trims and rear bass traps make the empty room feel finished.
            foreach(float x in new[]{-3.86f,3.86f})
            {
                Box(dressing,"Control skirting",V(x,.10f,0),V(.07f,.20f,7.7f),wood);
                Box(dressing,"Booth skirting",V(x,.10f,7),V(.07f,.20f,5.8f),wood);
                Box(dressing,"Booth upper trim",V(x,3.13f,7),V(.12f,.13f,5.8f),wood);
            }
            Box(dressing,"Rear walnut trim",V(0,.10f,9.76f),V(7.6f,.20f,.08f),wood);
            foreach(float x in new[]{-3.3f,3.3f}){
                Box(dressing,"Live room bass trap",V(x,1.55f,9.52f),V(.46f,2.8f,.48f),dark);
                for(int i=0;i<5;i++)Box(dressing,"Bass trap rib",V(x, .55f+i*.47f,9.25f),V(.43f,.055f,.07f),wood);
            }
            Box(dressing,"Drum rug",V(1.85f,.012f,8.3f),V(3.3f,.024f,2.8f),fabric);
            // Wall-mounted rack at the back of the control room, out of the camera path.
            Box(dressing,"Record shelf",V(-2.55f,.95f,-3.58f),V(2.0f,.065f,.30f),wood);
            for(int i=0;i<8;i++){float x=-3.33f+i*.17f;Box(dressing,"Record spine "+i,V(x,1.14f,-3.63f),V(.11f,.30f,.23f),i%3==0?brass:i%3==1?dark:wood);}
            // Small inset wall lights with emissive faces, plus a steady warm accent.
            foreach(float x in new[]{-3.48f,3.48f}){
                Box(dressing,"Booth wall sconce",V(x,2.50f,9.63f),V(.14f,.35f,.16f),dark);
                Box(dressing,"Booth sconce diffuser",V(x,2.50f,9.53f),V(.08f,.24f,.025f),amber);
            }
            var l=Group("Live room warm accent - realtime",root);l.position=V(-2.6f,2.6f,8.4f);var light=l.gameObject.AddComponent<Light>();light.type=LightType.Point;light.lightmapBakeType=LightmapBakeType.Realtime;light.intensity=2.0f;light.range=4.5f;light.color=C("FFD0A2");light.shadows=LightShadows.None;
            // Frame the personal poster without the reverse exterior lettering; establish mic and drums earlier.
            if(film.shots!=null&&film.shots.Length>=8){film.shots[3]=new EnvironmentPreview.Shot(V(-2.0f,1.75f,-2.2f),V(-2.50f,1.75f,-2.72f),V(-2.65f,1.75f,-3.75f),4);film.shots[6]=new EnvironmentPreview.Shot(V(2.0f,1.65f,5.7f),V(.65f,1.55f,6.15f),V(-.9f,1.25f,7.1f),6);}
            if(film.onAir!=null)film.onAir.characterSize*=.90f;
            EditorUtility.SetDirty(film);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
            Debug.Log("Phase 4 applied. Play-test, then bake lighting again and run Validate Submission.");
        }
        [MenuItem("After Hours/Validate Submission")]
        public static void Validate()
        {
            if(!Ready()){Debug.LogError("Open AfterHours in Edit Mode first.");return;}
            var film=Object.FindFirstObjectByType<AfterHoursFilm>();var storm=Object.FindFirstObjectByType<StormSequence>();var env=GameObject.Find("01 - ENVIRONMENT");
            var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);var particles=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);var models=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Select(r=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)).Where(p=>!string.IsNullOrEmpty(p)&&(p.EndsWith(".glb")||p.EndsWith(".fbx"))).Distinct().ToArray();
            var lines=new List<string>();
            void Check(string name,bool ok){lines.Add((ok?"PASS: ":"CHECK: ")+name);}
            Check("URP active",GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset);
            Check("Exterior and both interior groups",env!=null&&env.transform.Find("Exterior - Studio Entrance")!=null&&env.transform.Find("Interior 01 - Control Room")!=null&&env.transform.Find("Interior 02 - Recording Booth")!=null);
            Check("At least two imported mesh assets ("+models.Length+")",models.Length>=2);
            Check("Baked and realtime light components",lights.Any(l=>l.lightmapBakeType==LightmapBakeType.Baked)&&lights.Any(l=>l.lightmapBakeType==LightmapBakeType.Realtime));
            Check("Actual baked lightmaps ("+LightmapSettings.lightmaps.Length+")",LightmapSettings.lightmaps.Length>0&&LightmapSettings.lightmaps.Any(l=>l!=null&&l.lightmapColor!=null));
            Check("Custom atmosphere shader in project",Shader.Find("AfterHours/Atmosphere")!=null);
            Check("Two particles and triggered dust reference",particles.Length>=2&&storm!=null&&storm.dust!=null&&storm.rain!=null);
            Check("Non-particle lightning LineRenderer",storm!=null&&storm.bolt!=null);
            Check("Storm audio and realtime lightning",storm!=null&&storm.thunder!=null&&storm.lightning!=null&&storm.rainAudio!=null);
            Check("Door sound and animation references",film!=null&&film.entranceDoor!=null&&film.boothDoor!=null&&film.doorSound!=null);
            Check("Animated level meters",film!=null&&film.meters!=null&&film.meters.Length>0&&film.meters.All(m=>m!=null));
            Check("Start and replay UI",film!=null&&film.startButton!=null&&film.replayButton!=null&&film.titleScreen!=null&&film.endScreen!=null);
            Check("Easter egg object",GameObject.Find("Easter egg - GO AHEAD demo tape")!=null);
            Check("AfterHours is first enabled build scene",EditorBuildSettings.scenes.FirstOrDefault(s=>s.enabled)?.path==ScenePath);
            Debug.Log("AFTER HOURS — Submission readiness (structural checks only)\n"+string.Join("\n",lines)+"\nManually verify visuals, playback, audio, replay and Windows build.");
        }
    }
}
