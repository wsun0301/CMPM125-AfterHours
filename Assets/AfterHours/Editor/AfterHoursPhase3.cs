using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AfterHours.Editor
{
    public static class AfterHoursPhase3
    {
        const string Root="Assets/AfterHours";
        const string Path=Root+"/Scenes/AfterHours.unity";
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
        static Transform Group(string name,Transform parent=null){var t=new GameObject(name).transform;if(parent!=null)t.SetParent(parent,false);return t;}
        static Material Mat(string name,Color color,float glow=0f)
        {
            string p=Root+"/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.35f);
            if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*glow);}
            EditorUtility.SetDirty(m);return m;
        }
        static Transform Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat,bool bake=true)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;
            if(bake)GameObjectUtility.SetStaticEditorFlags(g,StaticEditorFlags.ContributeGI);return g.transform;
        }
        static TextMesh Label(Transform p,string name,string text,Vector3 pos,float width,Color color)
        {
            var t=Group(name,p);t.localPosition=pos;var mesh=t.gameObject.AddComponent<TextMesh>();mesh.text=text;mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");mesh.fontSize=80;mesh.characterSize=.08f;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;mesh.color=color;
            var r=t.GetComponent<MeshRenderer>();r.sharedMaterial=mesh.font.material;t.localScale=Vector3.one*(width/Mathf.Max(.001f,r.bounds.size.x));return mesh;
        }
        static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 size,Vector2 pos)
        {
            var g=new GameObject(name,typeof(RectTransform));var r=g.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.sizeDelta=size;r.anchoredPosition=pos;return r;
        }
        static RectTransform Full(Transform parent,string name)
        {
            var r=Rect(parent,name,Vector2.zero,Vector2.zero,Vector2.zero);r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        static Image ImageAt(RectTransform r,Color color){var img=r.gameObject.AddComponent<Image>();img.color=color;return img;}
        static Text TextAt(Transform parent,string name,string value,int fontSize,Color color,Vector2 size,Vector2 pos,Vector2 anchor)
        {
            var r=Rect(parent,name,anchor,size,pos);var text=r.gameObject.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text=value;text.fontSize=fontSize;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;
        }
        static Button ButtonAt(Transform parent,string text,Vector2 pos)
        {
            var r=Rect(parent,text,new Vector2(.5f,.5f),new Vector2(290,62),pos);var img=ImageAt(r,C("E5B680"));var button=r.gameObject.AddComponent<Button>();button.targetGraphic=img;
            var colors=button.colors;colors.highlightedColor=C("FFF0D7");colors.pressedColor=C("B88B5E");button.colors=colors;
            TextAt(r,"Label",text,23,C("18212B"),new Vector2(280,60),Vector2.zero,new Vector2(.5f,.5f));return button;
        }
        static CanvasGroup Panel(Transform canvas,string name)
        {
            var r=Full(canvas,name);ImageAt(r,new Color(.035f,.055f,.085f,.82f));return r.gameObject.AddComponent<CanvasGroup>();
        }
        [MenuItem("After Hours/Apply Phase 3 - Film and UI")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=Path){Debug.LogError("Open AfterHours in Edit Mode first.");return;}
            if(GameObject.Find("05 - FINAL FILM")!=null){Debug.Log("Phase 3 is already applied.");return;}
            var env=GameObject.Find("01 - ENVIRONMENT");var storm=GameObject.Find("04 - STORM AND POLISH");var cam=Camera.main;
            if(env==null||storm==null||cam==null){Debug.LogError("Apply phases 1 and 2 first.");return;}
            var ext=env.transform.Find("Exterior - Studio Entrance");var control=env.transform.Find("Interior 01 - Control Room");var booth=env.transform.Find("Interior 02 - Recording Booth");var partition=env.transform.Find("Studio Window and Doorway");
            if(ext==null||control==null||booth==null||partition==null){Debug.LogError("Missing environment groups.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var root=Group("05 - FINAL FILM");var film=root.gameObject.AddComponent<AfterHoursFilm>();film.filmCamera=cam;
            var preview=cam.GetComponent<EnvironmentPreview>();if(preview!=null)preview.enabled=false;
            film.entranceDoor=ext.Find("Entrance Door Pivot");film.boothDoor=partition.Find("Booth Door Pivot");
            if(film.entranceDoor!=null)film.entranceDoor.localRotation=Quaternion.identity;
            if(film.boothDoor!=null)film.boothDoor.localRotation=Quaternion.identity;
            var lamp=partition.Find("Recording sign indicator");if(lamp!=null)film.recordingLamp=lamp.GetComponent<Renderer>();var sign=partition.Find("Recording sign");if(sign!=null)film.onAir=sign.GetComponent<TextMesh>();
            var dressing=Group("Studio dressing and personal detail",root);
            var walnut=Mat("AH_P3_Walnut",C("78553D"));var black=Mat("AH_P3_Black",C("202832"));var cream=Mat("AH_P3_Cream",C("EACB9B"));var green=Mat("AH_P3_Meter",C("8EEAB8"),1.8f);var cover=Mat("AH_P3_Cover",C("355B68"));var gold=Mat("AH_P3_Gold",C("E3A96C"),.4f);
            // Decorative slats and a low bench break up the blank booth walls.
            for(int i=0;i<13;i++)Box(dressing,"Booth walnut slat "+i,V(-3.74f,1.55f,5.05f+i*.34f),V(.09f,2.5f,.085f),walnut);
            Box(dressing,"Live room bench",V(-2.8f,.42f,8.85f),V(1.6f,.35f,.6f),black);
            Box(dressing,"Live room bench base",V(-2.8f,.17f,8.85f),V(1.45f,.34f,.48f),walnut);
            for(int i=0;i<12;i++)Box(dressing,"Control walnut slat "+i,V(-3.74f,1.55f,-2.9f+i*.4f),V(.09f,2.55f,.07f),walnut);
            // The cover is an original stylized nod to the user's demo tape, not a reproduction of its art.
            var art=Group("Easter egg - GO AHEAD demo tape",dressing);art.position=V(-2.65f,1.75f,-3.75f);art.rotation=Quaternion.Euler(0,180,0);
            Box(art,"Frame",Vector3.zero,V(.76f,.86f,.08f),black);Box(art,"Cover",V(0,0,-.047f),V(.68f,.78f,.015f),cover);
            Box(art,"Graphic stripe",V(0,.05f,-.059f),V(.57f,.035f,.008f),gold);Label(art,"Album title","GO AHEAD",V(0,.20f,-.064f),.55f,C("FFE5BA"));Label(art,"Album subtitle","DEMO TAPE / 2024",V(0,-.20f,-.064f),.54f,C("E8E5D9"));
            var meter=Group("Animated studio level meter",dressing);meter.position=V(-.8f,1.38f,1.25f);
            Box(meter,"Meter housing",V(0,.12f,.06f),V(.76f,.28f,.10f),black,false);var bars=Group("Signal bars",meter);bars.localPosition=V(0,.03f,-.008f);film.meters=new Transform[10];
            for(int i=0;i<10;i++)film.meters[i]=Box(bars,"Signal "+i,V(-.29f+i*.064f,.03f,-.005f),V(.045f,.06f,.018f),green,false);
            var lighting=Group("Final focal lighting",root);var key=Group("Recording microphone key - realtime",lighting);key.position=V(-.4f,2.75f,5.8f);key.rotation=Quaternion.LookRotation(V(-1.15f,1.1f,7.05f)-key.position);film.microphoneKey=key.gameObject.AddComponent<Light>();film.microphoneKey.type=LightType.Spot;film.microphoneKey.spotAngle=65;film.microphoneKey.range=5;film.microphoneKey.color=C("FFE0BD");film.microphoneKey.intensity=5;film.microphoneKey.lightmapBakeType=LightmapBakeType.Realtime;
            var volume=storm.GetComponentInChildren<Volume>();if(volume!=null&&volume.sharedProfile!=null){var profile=volume.sharedProfile;if(!profile.TryGet<ColorAdjustments>(out var grade)){grade=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(grade,profile);}grade.postExposure.Override(.65f);grade.contrast.Override(4f);EditorUtility.SetDirty(profile);EditorUtility.SetDirty(grade);}
            var audio=Group("Door and session audio",root);film.effects=audio.gameObject.AddComponent<AudioSource>();film.effects.playOnAwake=false;film.doorSound=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Door.wav");var music=Group("Original session instrumental",audio).gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;music.volume=.34f;music.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/Session.wav");film.sessionMusic=music;
            // Shot duration totals: 6, 5, 6, 4, 4, 5, 6, 5 = 41 seconds.
            film.shots=new[]{
                new EnvironmentPreview.Shot(V(-4.5f,1.9f,-12),V(-1.6f,1.8f,-8.3f),V(-.5f,2.5f,-4),6),
                new EnvironmentPreview.Shot(V(2.3f,1.65f,-6),V(2.3f,1.65f,-1.5f),V(2.3f,1.6f,2.4f),5),
                new EnvironmentPreview.Shot(V(-2.5f,1.65f,-1.5f),V(.45f,1.65f,-.8f),V(-.85f,1.2f,2.35f),6),
                new EnvironmentPreview.Shot(V(-2.5f,1.65f,-2.0f),V(-2.65f,1.72f,-2.7f),V(-2.65f,1.75f,-3.75f),4),
                new EnvironmentPreview.Shot(V(2.45f,1.65f,1.05f),V(2.45f,1.65f,2.35f),V(2.45f,1.55f,4.1f),4),
                new EnvironmentPreview.Shot(V(2.45f,1.65f,2.35f),V(2.45f,1.65f,5.65f),V(1.85f,1.2f,8.3f),5),
                new EnvironmentPreview.Shot(V(2.25f,1.7f,5.5f),V(.9f,1.55f,6.0f),V(-1.15f,1.2f,7.05f),6),
                new EnvironmentPreview.Shot(V(-.1f,1.35f,6.0f),V(-.62f,1.42f,6.45f),V(-1.15f,1.4f,7.05f),5)};
            film.entryOpenAt=4.1f;film.boothOpenAt=21.5f;film.recordAt=28.5f;
            var cg=new GameObject("Cinematic UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));cg.transform.SetParent(root,false);var canvas=cg.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;var scaler=cg.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            film.chapter=TextAt(cg.transform,"Chapter label","",22,C("E6D0AC"),new Vector2(450,60),new Vector2(255,-50),new Vector2(0,1));
            film.recordingLabel=TextAt(cg.transform,"Recording status","",20,C("F09B89"),new Vector2(280,50),new Vector2(-170,-50),new Vector2(1,1));
            var f=Full(cg.transform,"Cut fade");var fi=ImageAt(f,Color.black);fi.raycastTarget=false;film.fade=f.gameObject.AddComponent<CanvasGroup>();film.fade.alpha=0;film.fade.blocksRaycasts=false;
            film.titleScreen=Panel(cg.transform,"Start screen");var title=film.titleScreen.transform;
            TextAt(title,"Eyebrow","A  S T U D I O  F I L M",24,C("E5B680"),new Vector2(900,55),new Vector2(0,175),new Vector2(.5f,.5f));
            TextAt(title,"Title","AFTER HOURS",94,C("F2E9DA"),new Vector2(1450,150),new Vector2(0,70),new Vector2(.5f,.5f));
            TextAt(title,"Subtitle","A late-night recording session",28,C("B7C4D4"),new Vector2(900,55),new Vector2(0,-25),new Vector2(.5f,.5f));
            film.startButton=ButtonAt(title,"BEGIN SESSION",new Vector2(0,-140));
            film.endScreen=Panel(cg.transform,"End screen");var end=film.endScreen.transform;
            TextAt(end,"End title","SESSION COMPLETE",65,C("F2E9DA"),new Vector2(1450,130),new Vector2(0,115),new Vector2(.5f,.5f));
            TextAt(end,"Credit","Weichen Sun  /  CMPM 125",27,C("E5B680"),new Vector2(1000,60),new Vector2(0,15),new Vector2(.5f,.5f));
            film.replayButton=ButtonAt(end,"REPLAY",new Vector2(0,-110));film.endScreen.alpha=0;film.endScreen.blocksRaycasts=false;film.endScreen.interactable=false;
            if(Object.FindFirstObjectByType<EventSystem>()==null){var es=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.transform.SetParent(root,false);es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();Selection.activeGameObject=root.gameObject;
            Debug.Log("Phase 3 applied. Press Play and click Begin Session. Re-bake lighting before final build.");
        }
        [MenuItem("After Hours/Set Film as Build Scene")]
        public static void BuildScene(){if(SceneManager.GetActiveScene().path!=Path){Debug.LogError("Open AfterHours first.");return;}EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Path,true)};Debug.Log("AfterHours is the sole build scene. Use File > Build Profiles for Windows.");}
    }
}
