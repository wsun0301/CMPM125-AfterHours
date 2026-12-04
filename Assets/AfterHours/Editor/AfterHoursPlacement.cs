using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterHours.Editor
{
    // Placement-only pass. Operates on existing scene objects, not a scene rebuild.
    public static class AfterHoursPlacement
    {
        const string ScenePath = "Assets/AfterHours/Scenes/AfterHours.unity";
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Transform Child(Transform parent,string name) => parent == null ? null : parent.Find(name);
        static Transform Find(Transform parent,string name) => parent == null ? null : parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        static void Move(Transform t,Vector3 p)
        {
            if(t==null)return;
            Undo.RecordObject(t,"Align "+t.name);t.position=p;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        static void Scale(Transform t,Vector3 s)
        {
            if(t==null)return;
            Undo.RecordObject(t,"Size "+t.name);t.localScale=s;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        static bool BoundsOf(Transform t,out Bounds b)
        {
            b=new Bounds();if(t==null)return false;
            bool found=false;
            foreach(var r in t.GetComponentsInChildren<Renderer>())
            {
                if(!(r is MeshRenderer || r is SkinnedMeshRenderer)||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                if(!found){b=r.bounds;found=true;}else b.Encapsulate(r.bounds);
            }
            return found;
        }
        static void Ground(Transform t,float x,float y,float z)
        {
            if(!BoundsOf(t,out Bounds b)){Debug.LogWarning("Placement: missing model bounds for "+(t==null?"missing model":t.name));return;}
            Move(t,t.position+V(x-b.center.x,y-b.min.y,z-b.center.z));
        }
        static float Top(Transform t,float fallback=0f) => BoundsOf(t,out Bounds b)?b.max.y:fallback;
        static void MountBox(Transform t,Vector3 center,Vector3 size){Move(t,center);Scale(t,size);}
        static Transform MakeBox(Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
        {
            var t=Child(parent,name);
            if(t==null){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;Undo.RegisterCreatedObjectUndo(go,"Add "+name);t=go.transform;Undo.SetTransformParent(t,parent,"Parent "+name);}
            MountBox(t,pos,size);
            var r=t.GetComponent<Renderer>();if(r!=null&&mat!=null){Undo.RecordObject(r,"Set stand material");r.sharedMaterial=mat;}
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.ContributeGI);
            return t;
        }
        [MenuItem("After Hours/Fix Object Placement")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath){Debug.LogError("Open AfterHours in Edit Mode first.");return;}
            var env=GameObject.Find("01 - ENVIRONMENT");var film=Object.FindFirstObjectByType<AfterHoursFilm>();
            if(env==null||film==null){Debug.LogError("Apply phases 1-3 first.");return;}
            var ext=Child(env.transform,"Exterior - Studio Entrance");var ctrl=Child(env.transform,"Interior 01 - Control Room");var booth=Child(env.transform,"Interior 02 - Recording Booth");var partition=Child(env.transform,"Studio Window and Doorway");
            if(ext==null||ctrl==null||booth==null||partition==null){Debug.LogError("Placement: expected environment groups not found.");return;}
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            // Use a single Undo group and leave saving to the user for review.
            Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("After Hours - Fix Object Placement");
            float floor=Top(Child(ctrl,"Floor"));float liveFloor=Top(Child(booth,"Floor"));
            var desk=Child(ctrl,"Imported studio desk");var mic=Child(booth,"Imported microphone");var drums=Child(booth,"Imported drum kit");
            // Re-center floor rugs and put the imported meshes exactly on their surfaces.
            var deskRug=Child(ctrl,"Desk rug");
            MountBox(deskRug,V(-.9f,floor+.012f,1.80f),V(4.55f,.024f,3.65f));
            Ground(desk,-.9f,Top(deskRug,floor)+.002f,2.35f);
            var micRug=Child(booth,"Recording rug");
            MountBox(micRug,V(-1.30f,liveFloor+.012f,7.05f),V(2.65f,.024f,2.6f));
            Ground(mic,-1.30f,Top(micRug,liveFloor)+.002f,7.05f);
            var final=GameObject.Find("06 - FINAL POLISH");var p4=final==null?null:Child(final.transform,"Architectural finishing");
            var drumRug=Child(p4,"Drum rug");
            MountBox(drumRug,V(1.85f,liveFloor+.012f,8.35f),V(3.25f,.024f,2.95f));
            Ground(drums,1.85f,Top(drumRug,liveFloor)+.002f,8.35f);
            // Seat the rear rack against the inside of the front wall. Keep its LED row on its face.
            Move(Child(ctrl,"Rear equipment console"),V(-2.55f,floor+.65f,-3.49f));
            Move(Child(ctrl,"Console walnut top"),V(-2.55f,floor+1.34f,-3.49f));
            for(int i=0;i<5;i++)Move(Child(ctrl,"Rack indicator "+i),V(-3.3f+i*.16f,floor+1f,-3.198f));
            // Keep the poster on the wall, not floating in front of it, with its frame over the cabinet.
            var dressing=Child(film.transform,"Studio dressing and personal detail");
            var art=Child(dressing,"Easter egg - GO AHEAD demo tape");
            Move(art,V(-2.55f,2.0f,-3.783f));
            // Relocate shelf away from the console and frame; put each record on its shelf.
            var shelf=Child(p4,"Record shelf");
            Move(shelf,V(-.35f,1.12f,-3.66f));
            for(int i=0;i<8;i++)Move(Child(p4,"Record spine "+i),V(-1.13f+i*.17f,1.3025f,-3.66f));
            // Put meter on a small freestanding equipment rack beside the desk, not in mid-air.
            var meter=Child(dressing,"Animated studio level meter");
            if(meter!=null&&dressing!=null)
            {
                float x=1.72f;float z=1.92f;
                if(BoundsOf(desk,out Bounds db))x=Mathf.Clamp(db.max.x+.55f,1.72f,1.80f);
                var black=AssetDatabase.LoadAssetAtPath<Material>("Assets/AfterHours/Materials/AH_P3_Black.mat");
                var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/AfterHours/Materials/AH_P3_Walnut.mat");
                var stand=MakeBox(dressing,"Meter equipment rack",V(x,floor+.49f,z),V(.58f,.98f,.40f),black);
                var cap=MakeBox(dressing,"Meter rack walnut top",V(x,Top(stand)+.035f,z),V(.68f,.07f,.48f),wood);
                Scale(meter,Vector3.one*.8f);Move(meter,V(x,Top(cap)+.018f,z));
            }
            // Bench base meets the floor and seat; keep it out of the microphone and drum footprints.
            MountBox(Child(dressing,"Live room bench base"),V(-2.8f,liveFloor+.145f,8.95f),V(1.45f,.29f,.48f));
            MountBox(Child(dressing,"Live room bench"),V(-2.8f,liveFloor+.465f,8.95f),V(1.6f,.35f,.60f));
            // Acoustic panels touch the wall; slats have enough depth to anchor through the backing panels.
            for(int i=0;i<6;i++){
                Move(Child(ctrl,"Acoustic panel L "+i),V(-3.835f,1.65f,-2.9f+i*1.05f));
                Move(Child(ctrl,"Acoustic panel R "+i),V(3.835f,1.65f,-2.9f+i*1.05f));}
            for(int i=0;i<4;i++){
                Move(Child(booth,"Left acoustic panel "+i),V(-3.835f,1.65f,4.85f+i*1.1f));
                Move(Child(booth,"Right acoustic panel "+i),V(3.835f,1.65f,4.85f+i*1.1f));}
            for(int i=0;i<7;i++)Move(Child(booth,"Back acoustic panel "+i),V(-3.15f+i*1.05f,1.65f,9.835f));
            for(int i=0;i<12;i++)MountBox(Child(dressing,"Control walnut slat "+i),V(-3.79f,1.55f,-2.9f+i*.4f),V(.22f,2.55f,.07f));
            for(int i=0;i<13;i++)MountBox(Child(dressing,"Booth walnut slat "+i),V(-3.79f,1.55f,5.05f+i*.34f),V(.22f,2.5f,.085f));
            // Street windows centered within their actual facade bounds, not overhanging the ends.
            var storm=Object.FindFirstObjectByType<StormSequence>();var street=storm==null?null:Child(storm.transform,"Street dressing");
            foreach(string side in new[]{"West","East"})
            {
                var building=Child(street,side+" neighboring building");if(!BoundsOf(building,out Bounds bb))continue;
                for(int i=0;i<4;i++)Move(Child(street,side+" window recess "+i),V(Mathf.Lerp(bb.min.x+.95f,bb.max.x-.95f,i/3f),4.9f,bb.min.z-.055f));
            }
            // Exterior step ends flush against the facade and is centered on the doorway.
            MountBox(Child(ext,"Entrance step"),V(2.3f,.025f,-4.80f),V(2.1f,.10f,1.25f));
            // Close tiny gaps at door jambs without changing the pivot animation or runtime references.
            if(film.entranceDoor!=null){MountBox(Child(film.entranceDoor,"Door leaf"),film.entranceDoor.TransformPoint(V(-.8f,1.175f,0)),V(1.57f,2.33f,.09f));}
            if(film.boothDoor!=null){MountBox(Child(film.boothDoor,"Door leaf"),film.boothDoor.TransformPoint(V(-.75f,1.195f,0)),V(1.47f,2.37f,.09f));}
            // Re-aim the existing shot targets; keep shot timing and trigger times unchanged.
            Undo.RecordObject(film,"Align cinematic framing");
            if(film.shots!=null&&film.shots.Length>=8)
            {
                var s=film.shots[3];s.from=V(-2.10f,1.85f,-2.0f);s.to=V(-2.35f,1.88f,-2.65f);s.target=V(-2.55f,2f,-3.71f);film.shots[3]=s;
                if(BoundsOf(mic,out Bounds mb))
                {
                    Vector3 focus=V(mb.center.x,Mathf.Lerp(mb.min.y,mb.max.y,.82f),mb.center.z);
                    s=film.shots[6];s.target=V(mb.center.x,Mathf.Lerp(mb.min.y,mb.max.y,.60f),mb.center.z);film.shots[6]=s;
                    s=film.shots[7];s.target=focus;film.shots[7]=s;
                    if(film.microphoneKey!=null){var t=film.microphoneKey.transform;Undo.RecordObject(t,"Aim microphone key");t.rotation=Quaternion.LookRotation(focus-t.position);}
                }
            }
            EditorUtility.SetDirty(film);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());Undo.CollapseUndoOperations(group);
            Selection.activeGameObject=env;
            Debug.Log("After Hours placement pass complete. Inspect in Scene/Game view. Ctrl+Z undoes the pass. Save if satisfied; rebake lighting afterward. No scene regenerated.");
        }
    }
}
