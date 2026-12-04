# AFTER HOURS — Phase 1
Unity 6 URP cinematic environment. Original Assets/Scenes/SampleScene.unity and build settings are preserved.

1. Extract package into the Unity project root (beside Assets, Packages and ProjectSettings).
2. Open Unity and wait for scripts to compile. If models/textures are missing, run `git lfs pull` and refresh Unity.
3. Choose **After Hours > Generate Cinematic Scene**. The tool creates and opens Assets/AfterHours/Scenes/AfterHours.unity. If it already exists, the menu opens it without overwriting changes.
4. Press Play for a looping six-shot, 35-second preview of the exterior, control room and recording room.
5. Inspect glass, models, lighting and camera angles. Commit generated scene, materials and .meta files after review.

Phase 1 is an environment blockout with provisional lighting and camera preview, not the final project. Storm, animated objects, audio, UI, Easter egg, non-particle effects, and actual baked lighting remain to be implemented. Local Unity compilation and visual verification are required.
