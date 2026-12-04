# After Hours — Phase 2

Install into the same Unity project root. Open the generated AfterHours scene, exit Play Mode, and select **After Hours > Apply Phase 2 - Storm and Lighting**. This modifies and saves the generated scene, not SampleScene. The menu is one-time/idempotent and will not overwrite existing Phase 2 objects. Commit Phase 1 first as a restore point.

Press Play and verify rain, two lightning pulses with thunder, dust and equipment sound on entry, brighter interior lighting, scaled signage, street dressing and post-processing. Rain/thunder/equipment WAVs are original procedural sound effects (not sourced from external packs).

Exit Play Mode, select **After Hours > Bake Lighting** and let Unity finish. Save the scene and generated lightmaps. If baking fails, open Window > Rendering > Lighting and inspect settings. The baked lights are configured but lightmaps must be generated locally.

This package has not been compiled or visually tested in Unity. Check the Console and Game view. Animated doors, final start/end UI, Easter egg, and Windows build remain for later phases.
