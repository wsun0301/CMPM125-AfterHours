# After Hours — manual layout camera and world-text correction

Reviewed against GitHub `wsun0301/CMPM125-AfterHours` main commit `b6080fff59d217d789c73c1c2d5aa19fc812cb83` (`my changes`).

## Apply
1. Save the scene and close Unity. Back up or commit any additional manual edits before extracting this ZIP into the project root (`E:\BeautifulCorner`).
2. Open Unity and `Assets/AfterHours/Scenes/AfterHours.unity` in Edit Mode. Wait for compilation and shader import.
3. Select **After Hours > Fix Text and Reframe Manual Layout**. Review the Console and any shot warnings. The menu is safe to run again after moving props.
4. Play the full film and replay. Check that all five world labels are readable from their front face and cannot show through solid walls. Inspect the desk, both meters, artwork, doorway, drums and microphone shots. Save with Ctrl+S if satisfied.
5. Run **After Hours > Validate Submission** again, verify the seven baked lightmaps remain present, and test the Windows build. This patch does not move baked geometry; a new lighting bake is not normally needed solely for these changes.

## Scope
- Uses a URP depth-tested, front-face-only shader with a dynamic font-atlas binding for all scene TextMesh labels. Canvas UI is unchanged.
- Reframes the eight existing shots against actual imported renderer bounds, preserving 41-second timing and all audio/animation trigger times. Shot 7 now emphasizes the drum kit and shot 8 the moved microphone. The existing realtime microphone spotlight is re-aimed, not moved.
- No furniture, rugs, walls, doors, meters, baked lights or imported asset transforms are overwritten. No scene regeneration. The prior exterior-only text workaround is disabled after the depth-tested material is assigned.
- Camera paths check conservative furniture bounds; if no safe candidate is found, the tool reports a warning and leaves the previous shot rather than forcing an obstructed path. Local visual verification is required; the patch was not compiled or rendered in Unity here.
- The manually duplicated level meter is included in the composition; this patch intentionally leaves meter animation references unchanged.
