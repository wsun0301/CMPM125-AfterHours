using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AfterHours.Editor
{
    public static class AfterHoursPhase2
    {
        const string Root = "Assets/AfterHours";
        const string ScenePath = Root + "/Scenes/AfterHours.unity";
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color c); return c; }
        static Transform Group(string n, Transform p=null) { var t=new GameObject(n).transform; if(p!=null)t.SetParent(p,false); return t; }
        static Material Mat(string n, Color c, Shader shader, float smooth=0.3f, Texture tex=null)
        {
            string path=Root+"/Materials/"+n+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",c);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(tex!=null)m.SetTexture("_BaseMap",tex);
            EditorUtility.SetDirty(m);return m;
        }
        static void Box(Transform p,string n,Vector3 pos,Vector3 size,Material m)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
            GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.ContributeGI);
        }
        static Light LightAt(Transform p,string n,Vector3 pos,Color c,float intensity,float range,LightmapBakeType bake)
        {
            var t=Group(n,p);t.position=pos;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=intensity;l.range=range;l.lightmapBakeType=bake;l.shadows=LightShadows.None;return l;
        }
        static void FitSign(Transform parent,string name,string words,float width,float height)
        {
            var t=parent.Find(name);if(t==null)return;
            var label=t.GetComponent<TextMesh>();if(label==null)return;
            label.text=words;t.localScale=Vector3.one;
            var renderer=t.GetComponent<Renderer>();if(renderer==null)return;
            var s=renderer.bounds.size;
            float scale=Mathf.Min(width/Mathf.Max(.001f,s.x),height/Mathf.Max(.001f,s.y));t.localScale=Vector3.one*scale;
        }
        static ParticleSystem Particles(Transform parent,string n,Vector3 pos,Vector3 box,Material m,bool isRain)
        {
            var t=Group(n,parent);t.position=pos;var ps=t.gameObject.AddComponent<ParticleSystem>();
            var main=ps.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=isRain?new ParticleSystem.MinMaxCurve(.75f,1.05f):new ParticleSystem.MinMaxCurve(3f,6f);
            main.startSpeed=0;main.startSize=isRain?new ParticleSystem.MinMaxCurve(.025f,.045f):new ParticleSystem.MinMaxCurve(.025f,.065f);
            main.startColor=isRain?new Color(.68f,.81f,1f,.6f):new Color(1f,.78f,.49f,.43f);main.maxParticles=isRain?3500:200;
            var emission=ps.emission;emission.rateOverTime=isRain?2200:22;
            var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=box;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(isRain?-1.4f:-.10f,isRain?-.8f:.10f);
            velocity.y=new ParticleSystem.MinMaxCurve(isRain?-10f:.03f,isRain?-8f:.18f);velocity.z=new ParticleSystem.MinMaxCurve(0f,isRain?.25f:.10f);
            // All velocity axes use two-constant curves for Unity's particle module.
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=m;r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});r.renderMode=isRain?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
            r.lengthScale=isRain?3f:1f;r.velocityScale=isRain?.10f:0f;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);return ps;
        }
        static AudioSource Source(Transform p,string n,AudioClip clip,bool loop,float volume)
        {
            var a=Group(n,p).gameObject.AddComponent<AudioSource>();a.clip=clip;a.loop=loop;a.playOnAwake=false;a.spatialBlend=0;a.volume=volume;return a;
        }
        [MenuItem("After Hours/Apply Phase 2 - Storm and Lighting")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying){Debug.LogWarning("Exit Play Mode first.");return;}
            if(SceneManager.GetActiveScene().path!=ScenePath){Debug.LogError("Open the generated AfterHours scene first.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var env=GameObject.Find("01 - ENVIRONMENT");var lighting=GameObject.Find("02 - LIGHTING (preview)");var cam=Camera.main;
            if(env==null||lighting==null||cam==null){Debug.LogError("Phase 1 hierarchy not found.");return;}
            var ext=env.transform.Find("Exterior - Studio Entrance");var control=env.transform.Find("Interior 01 - Control Room");var booth=env.transform.Find("Interior 02 - Recording Booth");var partition=env.transform.Find("Studio Window and Doorway");
            var fxShader=Shader.Find("AfterHours/Atmosphere");var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(ext==null||control==null||booth==null||partition==null||fxShader==null||lit==null){Debug.LogError("Required Phase 1 objects or shaders missing.");return;}
            var old=GameObject.Find("04 - STORM AND POLISH");if(old!=null){Debug.Log("Phase 2 already applied. Nothing overwritten.");return;}
            var root=Group("04 - STORM AND POLISH");
            FitSign(ext,"Studio title","AFTER HOURS",3.65f,.31f);FitSign(ext,"Studio subtitle","RECORDING STUDIO",2.9f,.12f);
            FitSign(partition,"Recording sign","ON AIR",.76f,.13f);FitSign(booth,"Booth wall lettering","LIVE ROOM / 02",2.65f,.18f);
            var ambient=C("71809B");RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=ambient*.65f;
            var asphalt=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/AH_WetAsphalt.mat");if(asphalt!=null){asphalt.SetFloat("_Smoothness",.65f);EditorUtility.SetDirty(asphalt);}
            var street=Group("Street dressing",root);var pavement=Mat("AH_StreetExtension",C("252B33"),lit,.6f);var concrete=Mat("AH_StreetConcrete",C("424750"),lit);var metal=Mat("AH_StreetMetal",C("20252D"),lit,.45f);
            Box(street,"Extended road",V(0,-.24f,-10),V(60,.22f,40),pavement);
            Box(street,"West neighboring building",V(-9,3.5f,1),V(8,7,12),concrete);Box(street,"East neighboring building",V(9,3.5f,1),V(8,7,12),concrete);
            for(int i=0;i<4;i++){Box(street,"West window recess "+i,V(-9+i*1.45f,4.9f,-5.06f),V(.85f,1.35f,.12f),metal);Box(street,"East window recess "+i,V(6+i*1.45f,4.9f,-5.06f),V(.85f,1.35f,.12f),metal);}
            Box(street,"West bollard",V(-2.8f,.48f,-5.6f),V(.16f,.96f,.16f),metal);Box(street,"East bollard",V(3.65f,.48f,-5.6f),V(.16f,.96f,.16f),metal);
            var key=lighting.transform.Find("Control key").GetComponent<Light>();key.intensity=6f;key.range=6f;
            var fill=lighting.transform.Find("Control fill").GetComponent<Light>();fill.intensity=5f;
            lighting.transform.Find("Booth blue key").GetComponent<Light>().intensity=5.5f;
            lighting.transform.Find("Booth warm rim").GetComponent<Light>().intensity=4f;
            var live=Group("Realtime accent lights",root);
            LightAt(live,"Microphone spotlight fill",V(-1.8f,2.3f,6.1f),C("E4D1B4"),3.8f,4f,LightmapBakeType.Realtime);
            LightAt(live,"Facade fill",V(-2.2f,2.7f,-6.2f),C("C5D8FF"),3.5f,7f,LightmapBakeType.Realtime);
            var baked=Group("Baked interior fixtures - generate lightmaps",root);
            LightAt(baked,"Baked control ceiling",V(-2f,2.85f,.4f),C("FFCDA0"),3.2f,5f,LightmapBakeType.Baked);
            LightAt(baked,"Baked live room ceiling",V(1.0f,2.8f,7.5f),C("A4C6FF"),2.4f,5f,LightmapBakeType.Baked);
            var light=Group("Lightning flash",live).gameObject.AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(38,-25,0);light.color=C("C7E0FF");light.intensity=0;light.lightmapBakeType=LightmapBakeType.Realtime;light.shadows=LightShadows.None;
            var fx=Group("Storm particle systems and bolt",root);
            var soft=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Shaders/SoftParticle.png");
            var rainMat=Mat("AH_RainParticle",Color.white,fxShader,.2f,soft);var dustMat=Mat("AH_DustParticle",Color.white,fxShader,.2f,soft);var lineMat=Mat("AH_LightningLine",C("D8EAFF"),fxShader);
            var rain=Particles(fx,"Exterior rain",V(0,8,-10),V(22,.2f,11),rainMat,true);
            var dust=Particles(fx,"Triggered control room dust",V(-.8f,1.45f,.7f),V(4.2f,1.8f,4.2f),dustMat,false);
            var bolt=Group("Lightning bolt - Line Renderer (non-particle VFX)",fx).gameObject.AddComponent<LineRenderer>();bolt.useWorldSpace=true;bolt.positionCount=7;bolt.SetPositions(new[]{V(-2.5f,11,4),V(-3.1f,9,4),V(-1.6f,8,4),V(-2.2f,6.5f,4),V(-.6f,5.8f,4),V(-1.2f,4.8f,4),V(-.4f,3.6f,4)});bolt.sharedMaterial=lineMat;bolt.startWidth=.075f;bolt.endWidth=.015f;bolt.startColor=Color.white;bolt.endColor=C("98BFFF");bolt.enabled=false;
            var audio=Group("Storm and triggered audio",root);
            var rainAudio=Source(audio,"Rain ambience",AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Rain.wav"),true,.48f);
            var effects=Source(audio,"Thunder and equipment SFX",null,false,1f);
            var seq=root.gameObject.AddComponent<StormSequence>();seq.tourCamera=cam;seq.rain=rain;seq.dust=dust;seq.lightning=light;seq.bolt=bolt;seq.deskKey=key;seq.deskIntensity=6f;seq.rainAudio=rainAudio;seq.effects=effects;seq.thunder=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Thunder.wav");seq.equipment=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Equipment.wav");
            var vp=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/Materials/AH_CinematicVolume.asset");if(vp==null){vp=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(vp,Root+"/Materials/AH_CinematicVolume.asset");var bloom=vp.Add<Bloom>(true);bloom.intensity.Override(.24f);bloom.threshold.Override(1.1f);var vignette=vp.Add<Vignette>(true);vignette.intensity.Override(.18f);var tone=vp.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);foreach(var component in vp.components) AssetDatabase.AddObjectToAsset(component,vp);EditorUtility.SetDirty(vp);}
            var volume=Group("Cinematic post processing",root).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=vp;cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var preview=cam.GetComponent<EnvironmentPreview>();if(preview!=null&&preview.shots.Length>=6){preview.shots[0]=new EnvironmentPreview.Shot(V(-4.5f,2.0f,-12),V(-1.6f,1.8f,-8.3f),V(-.5f,2.8f,-4),6);preview.shots[4]=new EnvironmentPreview.Shot(V(1.7f,1.65f,5.6f),V(.15f,1.5f,6.0f),V(-1.15f,1.15f,7.05f),7);}
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
            Debug.Log("After Hours Phase 2 applied. Press Play to verify storm, then use After Hours > Bake Lighting.");
        }
        [MenuItem("After Hours/Bake Lighting")]
        public static void Bake()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath){Debug.LogWarning("Open AfterHours in Edit Mode first.");return;}
            EditorSceneManager.SaveOpenScenes();
            if(!Lightmapping.BakeAsync())Debug.LogWarning("Bake could not start. Use Window > Rendering > Lighting > Generate Lighting.");
        }
    }
}
