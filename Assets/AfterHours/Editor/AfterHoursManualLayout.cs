using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterHours.Editor
{
    // Camera and text only. No furniture, room geometry, door pivots, or baked lights are moved.
    public static class AfterHoursManualLayout
    {
        private const string ScenePath = "Assets/AfterHours/Scenes/AfterHours.unity";
        private const string ShaderPath = "Assets/AfterHours/Shaders/WorldText.shader";
        private const string MaterialPath = "Assets/AfterHours/Materials/AH_WorldTextDepth.mat";
        private const float Clearance = .23f;
        private static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        private static Transform Find(Transform root,string name) => root == null ? null : root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static bool BoundsOf(Transform root,out Bounds b)
        {
            b = new Bounds(); bool found = false;
            if (root == null) return false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.GetComponent<TextMesh>() != null) continue;
                if (!found) { b = r.bounds; found = true; } else b.Encapsulate(r.bounds);
            }
            return found;
        }

        private static Bounds RequiredBounds(Transform root,string name)
        {
            if (!BoundsOf(Find(root,name),out Bounds b)) throw new InvalidOperationException("Missing renderer bounds: " + name);
            return b;
        }

        private static Bounds Room(Transform root)
        {
            Bounds floor = RequiredBounds(root,"Floor");
            return new Bounds(V(floor.center.x,floor.max.y+1.65f,floor.center.z),V(floor.size.x,3.3f,floor.size.z));
        }

        private static Vector3 Inside(Vector3 p,Bounds room)
        {
            p.x = Mathf.Clamp(p.x,room.min.x+.45f,room.max.x-.45f);
            p.z = Mathf.Clamp(p.z,room.min.z+.45f,room.max.z-.45f);
            p.y = Mathf.Clamp(p.y,room.min.y+.7f,room.max.y-.55f);
            return p;
        }

        private sealed class Obstacle
        {
            public Transform root;
            public Bounds bounds;
        }

        private static List<Obstacle> Obstacles(Transform environment,Transform dressing,Transform polish)
        {
            var result = new List<Obstacle>();
            var names = new[] { "Imported studio desk", "Imported microphone", "Imported drum kit", "Rear equipment console", "Console walnut top", "Live room bench", "Live room bench base", "Meter equipment rack", "Meter rack walnut top", "Animated studio level meter", "Record shelf", "Easter egg - GO AHEAD demo tape" };
            foreach (Transform root in new[] {environment,dressing,polish})
            {
                if (root == null) continue;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!names.Any(n => t.name == n || t.name.StartsWith(n + " (",StringComparison.Ordinal))) continue;
                    if (BoundsOf(t,out Bounds b)) result.Add(new Obstacle {root=t,bounds=b});
                }
            }
            return result;
        }

        private static bool PathClear(Vector3 from,Vector3 to,List<Obstacle> obstacles)
        {
            // Conservative swept camera clearance against the actual world-space furniture bounds.
            foreach (var ob in obstacles)
            {
                Bounds b = ob.bounds; b.Expand(Clearance*2f);
                Vector3 d = to-from;
                if (b.Contains(from) || b.Contains(to)) return false;
                if (d.sqrMagnitude > .000001f && b.IntersectRay(new Ray(from,d.normalized),out float distance) && distance <= d.magnitude) return false;
            }
            return true;
        }

        private static bool SightClear(Vector3 camera,Vector3 target,List<Obstacle> obstacles,params Transform[] subjects)
        {
            Vector3 d=target-camera;
            if(d.sqrMagnitude<.01f)return false;
            foreach(var ob in obstacles)
            {
                if(subjects.Any(s=>s!=null&&(ob.root==s||ob.root.IsChildOf(s)||s.IsChildOf(ob.root))))continue;
                // A subject can overlap its support or backing. Do not reject intersections at the focus itself.
                if(ob.bounds.Contains(target))continue;
                if(ob.bounds.IntersectRay(new Ray(camera,d.normalized),out float hit)&&hit<d.magnitude-.12f)return false;
            }
            return true;
        }

        private static bool Frame(EnvironmentPreview.Shot[] shots,int index,Vector3 target,Bounds room,
            List<Obstacle> obstacles,Vector3[] offsets,Vector3 endDelta,params Transform[] subjects)
        {
            foreach (Vector3 offset in offsets)
            {
                Vector3 from=Inside(target+offset,room);
                Vector3 to=Inside(from+endDelta,room);
                if(Vector3.Distance(from,target)<.4f||Vector3.Distance(to,target)<.3f)continue;
                if(Vector3.Distance(from,to)<.08f)continue;
                if(!PathClear(from,to,obstacles))continue;
                if(!SightClear(from,target,obstacles,subjects)||!SightClear(to,target,obstacles,subjects))continue;
                shots[index]=new EnvironmentPreview.Shot(from,to,target,shots[index].seconds);
                return true;
            }
            // Preserve a safe static fallback, rather than silently retaining the old target coordinates.
            foreach(Vector3 offset in offsets)
            {
                Vector3 p=Inside(target+offset,room);
                if(Vector3.Distance(p,target)<.4f||!PathClear(p,p,obstacles)||!SightClear(p,target,obstacles,subjects))continue;
                shots[index]=new EnvironmentPreview.Shot(p,p,target,shots[index].seconds);
                Debug.LogWarning("After Hours: shot "+(index+1)+" uses a static fallback because the preferred movement is obstructed.");
                return true;
            }
            Debug.LogWarning("After Hours: no clear framing candidate for shot "+(index+1)+"; retained previous shot. Review in Play Mode.");
            return false;
        }

        private static void FixText(Scene scene)
        {
            Shader shader=AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if(shader==null||!shader.isSupported)throw new InvalidOperationException("World text shader unavailable or unsupported. Check Unity shader errors.");
            Material material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(material==null)
            {
                material=new Material(shader){name="AH_WorldTextDepth"};
                AssetDatabase.CreateAsset(material,MaterialPath);
            }
            int count=0;
            foreach(GameObject root in scene.GetRootGameObjects())
            foreach(TextMesh label in root.GetComponentsInChildren<TextMesh>(true))
            {
                MeshRenderer r=label.GetComponent<MeshRenderer>();
                if(r==null)continue;
                Undo.RecordObject(r,"Use depth-tested world text");
                r.sharedMaterial=material;
                var atlas=label.GetComponent<WorldTextAtlas>();
                if(atlas==null)atlas=Undo.AddComponent<WorldTextAtlas>(label.gameObject);
                atlas.RefreshAtlas();
                EditorUtility.SetDirty(r);
                count++;
            }
            // The previous exterior-only hack is no longer needed: the shader handles occlusion and back faces for every label.
            foreach(GameObject root in scene.GetRootGameObjects())
            foreach(ExteriorSignVisibility old in root.GetComponentsInChildren<ExteriorSignVisibility>(true))
            {
                Undo.RecordObject(old,"Disable exterior-only text workaround"); old.enabled=false;
                if(old.signs==null)continue;
                foreach(Renderer sign in old.signs)if(sign!=null){Undo.RecordObject(sign,"Restore exterior label renderer");sign.enabled=true;}
            }
            Debug.Log("After Hours: applied depth-tested material to "+count+" world-space TextMesh labels. Screen UI unchanged.");
        }

        [MenuItem("After Hours/Fix Text and Reframe Manual Layout")]
        public static void Apply()
        {
            Scene scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.path!=ScenePath){Debug.LogError("Open AfterHours in Edit Mode first.");return;}
            var film=Object.FindFirstObjectByType<AfterHoursFilm>();
            var env=GameObject.Find("01 - ENVIRONMENT");
            if(film==null||env==null||film.shots==null||film.shots.Length!=8||film.filmCamera==null){Debug.LogError("Expected the existing eight-shot AfterHours film.");return;}
            var control=Find(env.transform,"Interior 01 - Control Room");
            var booth=Find(env.transform,"Interior 02 - Recording Booth");
            var ext=Find(env.transform,"Exterior - Studio Entrance");
            var partition=Find(env.transform,"Studio Window and Doorway");
            var dressing=Find(film.transform,"Studio dressing and personal detail");
            var polish=GameObject.Find("06 - FINAL POLISH")?.transform;
            if(control==null||booth==null||ext==null||partition==null||dressing==null){Debug.LogError("Missing expected scene groups; no changes applied.");return;}
            Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("After Hours - text depth and manual layout camera");
            try
            {
                var desk=Find(control,"Imported studio desk");var mic=Find(booth,"Imported microphone");var drums=Find(booth,"Imported drum kit");
                var art=Find(dressing,"Easter egg - GO AHEAD demo tape");
                var sign=Find(partition,"Recording sign");var title=Find(ext,"Studio title");
                if(desk==null||mic==null||drums==null||art==null||sign==null||title==null)throw new InvalidOperationException("Missing a film subject.");
                Bounds db=RequiredBounds(control,"Imported studio desk"),mb=RequiredBounds(booth,"Imported microphone"),drb=RequiredBounds(booth,"Imported drum kit");
                Bounds cr=Room(control),br=Room(booth);
                var entry=RequiredBounds(film.entranceDoor,"Door leaf");var inner=RequiredBounds(film.boothDoor,"Door leaf");
                var obstacles=Obstacles(env.transform,dressing,polish);
                var shots=(EnvironmentPreview.Shot[])film.shots.Clone();
                // Existing timing (6+5+6+4+4+5+6+5 = 41 seconds) and all trigger times are preserved.
                Vector3 exteriorFocus=Vector3.Lerp(title.position,V(entry.center.x,2f,entry.center.z),.25f);
                shots[0]=new EnvironmentPreview.Shot(V(exteriorFocus.x-4f,1.9f,entry.center.z-8f),V(exteriorFocus.x-1.3f,1.8f,entry.center.z-4.3f),exteriorFocus,shots[0].seconds);
                var entryFrom=V(entry.center.x,1.65f,entry.center.z-2f);var entryTo=V(entry.center.x,1.65f,entry.center.z+2.3f);
                if(PathClear(entryFrom,entryTo,obstacles))shots[1]=new EnvironmentPreview.Shot(entryFrom,entryTo,V(entry.center.x,1.65f,entry.center.z+5f),shots[1].seconds);
                else Debug.LogWarning("After Hours: entrance route intersects furniture bounds; retained previous entrance shot.");
                // Wide desk shot: include the two manually placed level meters when calculating the composition.
                var meters=dressing.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Animated studio level meter"||t.name.StartsWith("Animated studio level meter (",StringComparison.Ordinal)).ToArray();
                var deskSubjects=new List<Transform>{desk};deskSubjects.AddRange(meters);
                deskSubjects.AddRange(dressing.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Meter equipment rack",StringComparison.Ordinal)||t.name.StartsWith("Meter rack walnut top",StringComparison.Ordinal)));
                Bounds deskComposition=db;
                foreach(var meter in meters)if(BoundsOf(meter,out Bounds b))deskComposition.Encapsulate(b);
                Vector3 deskFocus=V(deskComposition.center.x,Mathf.Clamp(db.center.y+.2f,1.05f,1.65f),deskComposition.center.z);
                Frame(shots,2,deskFocus,cr,obstacles,new[]{V(-1.2f,.65f,-4.2f),V(1.4f,.65f,-4.2f),V(0,.9f,-4.3f),V(-2f,1f,-3.5f)},V(1.5f,-.1f,.30f),deskSubjects.ToArray());
                Vector3 artFocus=art.position;
                Frame(shots,3,artFocus,cr,obstacles,new[]{V(1.35f,-.05f,2.25f),V(.8f,-.05f,1.8f),V(0,.15f,2.2f),V(1.75f,.2f,2.6f)},V(-.45f,0,-.35f),art);
                // Approach the current booth opening. Tilt up enough to include the recording sign before the passage.
                var signFrom=V(inner.center.x,1.65f,inner.center.z-2.6f);var signTo=V(inner.center.x,1.7f,inner.center.z-1.75f);
                if(PathClear(signFrom,signTo,obstacles))shots[4]=new EnvironmentPreview.Shot(signFrom,signTo,V(sign.position.x,2.28f,sign.position.z),shots[4].seconds);
                else Debug.LogWarning("After Hours: booth approach intersects furniture bounds; retained previous approach shot.");
                var passageFrom=V(inner.center.x,1.65f,inner.center.z-1.55f);var passageTo=V(inner.center.x,1.65f,inner.center.z+1.15f);
                if(PathClear(passageFrom,passageTo,obstacles))shots[5]=new EnvironmentPreview.Shot(passageFrom,passageTo,V(inner.center.x,1.6f,inner.center.z+3.4f),shots[5].seconds);
                else Debug.LogWarning("After Hours: booth passage intersects furniture bounds; retained previous passage shot.");
                // A dedicated drum shot, then a close-up at the actual moved microphone head.
                Vector3 drumFocus=V(drb.center.x,Mathf.Lerp(drb.min.y,drb.max.y,.58f),drb.center.z);
                Frame(shots,6,drumFocus,br,obstacles,new[]{V(-1.65f,.9f,-2.7f),V(.85f,.9f,-2.6f),V(-2.3f,1.1f,-1.75f),V(1.25f,1.2f,1.8f)},V(.45f,-.15f,.3f),drums);
                Vector3 micFocus=V(mb.center.x,Mathf.Lerp(mb.min.y,mb.max.y,.87f),mb.center.z);
                Frame(shots,7,micFocus,br,obstacles,new[]{V(.85f,.12f,-1.2f),V(-.85f,.18f,-1.2f),V(1.2f,.1f,-.55f),V(-1.2f,.15f,.45f),V(.8f,.12f,1.25f)},V(-.16f,-.02f,.22f),mic);
                FixText(scene);
                Undo.RecordObject(film,"Reframe eight cinematic shots");film.shots=shots;EditorUtility.SetDirty(film);
                // Only re-aim the existing realtime light; preserve its transform position and intensity trigger.
                if(film.microphoneKey!=null){Undo.RecordObject(film.microphoneKey.transform,"Aim realtime microphone key");Vector3 aim=micFocus-film.microphoneKey.transform.position;if(aim.sqrMagnitude>.0001f)film.microphoneKey.transform.rotation=Quaternion.LookRotation(aim);}
                Undo.RecordObject(film.filmCamera.transform,"Preview first shot");film.filmCamera.transform.SetPositionAndRotation(shots[0].from,Quaternion.LookRotation(shots[0].target-shots[0].from));
                EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();Undo.CollapseUndoOperations(undo);
                Debug.Log($"After Hours manual-layout camera pass: desk {db.center:F2}; drums {drb.center:F2}; microphone {micFocus:F2}; {meters.Length} level meters in composition. No furniture moved. Test all shots, save the scene, and validate before building.");
            }
            catch(Exception e){Undo.RevertAllDownToGroup(undo);Debug.LogError("After Hours camera/text patch stopped: "+e.Message);}
        }
    }
}
