using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterHours.Editor
{
    // A placement-preserving, repeatable repair for the latest manual layout.
    public static class AfterHoursMeterSign
    {
        const string ScenePath = "Assets/AfterHours/Scenes/AfterHours.unity";
        const string TexturePath = "Assets/AfterHours/Textures/ON_AIR.png";
        const string MaterialPath = "Assets/AfterHours/Materials/AH_OnAirPlate.mat";
        const string PlateName = "ON AIR - physical sign face";

        [MenuItem("After Hours/Animate Both Meters and Restore ON AIR")]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
            { Debug.LogError("Open AfterHours in Edit Mode first."); return; }
            var film = Object.FindFirstObjectByType<AfterHoursFilm>();
            var dressing = film == null ? null : film.transform.Find("Studio dressing and personal detail");
            var partition = GameObject.Find("Studio Window and Doorway");
            var body = partition == null ? null : partition.transform.Find("Recording sign body");
            var label = film == null ? null : film.onAir;
            var oldRenderer = label == null ? null : label.GetComponent<MeshRenderer>();
            if (film == null || dressing == null || body == null || oldRenderer == null)
            { Debug.LogError("After Hours: expected film, meter group, recording sign body and original TextMesh."); return; }

            var meterGroups = dressing.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "Animated studio level meter" ||
                    t.name.StartsWith("Animated studio level meter (", StringComparison.Ordinal))
                .OrderBy(t => t.name, StringComparer.Ordinal).ToArray();
            var bars = new List<Transform>();
            if (meterGroups.Length < 2)
            { Debug.LogError("After Hours: expected at least two meter groups; no scene changes applied."); return; }
            foreach (Transform meter in meterGroups)
            {
                var holder = meter.Find("Signal bars");
                if (holder == null) { Debug.LogError("Missing Signal bars in " + meter.name); return; }
                var groupBars = new List<Transform>();
                for (int i = 0; i < 10; i++)
                {
                    var bar = holder.Find("Signal " + i);
                    if (bar == null) { Debug.LogError("Missing Signal " + i + " in " + meter.name); return; }
                    groupBars.Add(bar);
                }
                bars.AddRange(groupBars);
            }
            // Preserve any existing custom references, but do not duplicate animation entries.
            var combined = (film.meters ?? Array.Empty<Transform>()).Where(t => t != null)
                .Concat(bars).Distinct().ToArray();

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (shader == null || texture == null)
            { Debug.LogError("After Hours: ON AIR texture or URP Unlit shader missing. Reimport the patch."); return; }
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "AH_OnAirPlate" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else Undo.RecordObject(material, "Update ON AIR material");
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Cull", (float)CullMode.Back);
            material.SetFloat("_ZWrite", 1f);
            material.SetOverrideTag("RenderType", "Opaque");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("After Hours - Both meters and ON AIR sign");
            try
            {
                Undo.RecordObject(film, "Connect all meter bars");
                film.meters = combined;
                EditorUtility.SetDirty(film);

                // Keep the original TextMesh reference for the film's recording state logic,
                // but use an opaque, front-facing physical sign instead of dynamic font rendering.
                Undo.RecordObject(oldRenderer, "Hide legacy recording text");
                oldRenderer.enabled = false;
                EditorUtility.SetDirty(oldRenderer);
                Transform plate = body.Find(PlateName);
                if (plate == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    go.name = PlateName;
                    Undo.RegisterCreatedObjectUndo(go, "Create ON AIR sign face");
                    plate = go.transform;
                    Undo.SetTransformParent(plate, body, "Attach ON AIR to sign body");
                    var collider = go.GetComponent<Collider>();
                    if (collider != null) Undo.DestroyObjectImmediate(collider);
                }
                Undo.RecordObject(plate, "Fit ON AIR to existing housing");
                // Housing is a scaled unit cube. Negative local Z faces the control room.
                // Leave the original red recording indicator on the left unobstructed.
                plate.localPosition = new Vector3(.09f, 0f, -.53f);
                plate.localRotation = Quaternion.identity;
                plate.localScale = new Vector3(.76f, .78f, 1f);
                var renderer = plate.GetComponent<MeshRenderer>();
                Undo.RecordObject(renderer, "Set physical depth-tested sign material");
                renderer.sharedMaterial = material;
                renderer.enabled = true;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                // This small unlit graphic does not need a lightmap.
                GameObjectUtility.SetStaticEditorFlags(plate.gameObject, 0);
                EditorUtility.SetDirty(renderer);
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undo);
                AssetDatabase.SaveAssets();
                Debug.Log($"After Hours: {meterGroups.Length} level meters, {combined.Length} animated bars. Physical ON AIR sign restored; original recording indicator remains animated. No furniture, camera shots, audio or baked geometry moved. Save the scene and test playback.");
            }
            catch (Exception e)
            {
                Undo.RevertAllDownToGroup(undo);
                Debug.LogError("After Hours meter/sign repair stopped: " + e.Message);
            }
        }
    }
}
