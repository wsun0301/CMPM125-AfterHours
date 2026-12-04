using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AfterHours.Editor
{
    public static class AfterHoursFraming
    {
        [MenuItem("After Hours/Refine Camera and Exposure")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/AfterHours/Scenes/AfterHours.unity")
            { Debug.LogError("Open AfterHours in Edit Mode first."); return; }
            var film = Object.FindFirstObjectByType<AfterHoursFilm>();
            var storm = Object.FindFirstObjectByType<StormSequence>();
            if (film == null || film.shots == null || film.shots.Length < 8 || storm == null)
            { Debug.LogError("Apply phases 1-3 before refining the camera."); return; }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("After Hours - Camera and exposure");
            Undo.RecordObject(film, "Refine camera shots");
            // Doorway camera remains centered within the opening and looks straight ahead.
            var s = film.shots[1];
            s.from = new Vector3(2.3f,1.65f,-6f);
            s.to = new Vector3(2.3f,1.65f,-1.6f);
            s.target = new Vector3(2.3f,1.65f,2.8f);
            film.shots[1] = s;
            // Wider view of the personal artwork and cabinet.
            s = film.shots[3];
            s.from = new Vector3(-1.55f,1.75f,-1.25f);
            s.to = new Vector3(-2.15f,1.75f,-1.95f);
            s.target = new Vector3(-2.55f,1.78f,-3.71f);
            film.shots[3] = s;
            // Keep the lens facing the booth doorway until it has cleared the partition.
            s = film.shots[5];
            s.from = new Vector3(2.45f,1.65f,2.35f);
            s.to = new Vector3(2.45f,1.65f,5.65f);
            s.target = new Vector3(2.45f,1.5f,8.3f);
            film.shots[5] = s;
            var mic = GameObject.Find("Imported microphone");
            if (mic != null)
            {
                Bounds b = new Bounds(); bool found = false;
                foreach (var r in mic.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    if (!found) { b = r.bounds; found = true; } else b.Encapsulate(r.bounds);
                }
                if (found)
                {
                    Vector3 focus = new Vector3(b.center.x, Mathf.Lerp(b.min.y,b.max.y,.87f), b.center.z);
                    s = film.shots[7];
                    s.from = focus + new Vector3(.75f,.12f,-.95f);
                    s.to = focus + new Vector3(.48f,.08f,-.64f);
                    s.target = focus;
                    film.shots[7] = s;
                }
            }
            // Preserve the triggered lighting change while making equipment readable.
            Undo.RecordObject(storm, "Raise triggered desk light");
            storm.deskIntensity = 8f;
            var fill = GameObject.Find("Control fill");
            if (fill != null && fill.TryGetComponent<Light>(out var light))
            { Undo.RecordObject(light, "Increase control fill"); light.intensity = 6.5f; }
            var volume = storm.GetComponentInChildren<Volume>();
            if (volume != null && volume.sharedProfile != null && volume.sharedProfile.TryGet<ColorAdjustments>(out var grade))
            {
                Undo.RecordObject(grade, "Refine exposure");
                grade.postExposure.Override(1.05f);
                grade.contrast.Override(0f);
                EditorUtility.SetDirty(grade);
            }
            EditorUtility.SetDirty(film);
            EditorUtility.SetDirty(storm);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Undo.CollapseUndoOperations(group);
            Debug.Log("After Hours camera/exposure refined. Test in Play Mode, then save and bake lighting. Ctrl+Z can undo the adjustment before saving.");
        }
    }
}
