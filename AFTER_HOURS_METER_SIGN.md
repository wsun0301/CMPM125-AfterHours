# Meter and ON AIR repair

Based on main commit b6080fff59d217d789c73c1c2d5aa19fc812cb83.

Extract at the Unity project root and run After Hours > Animate Both Meters and Restore ON AIR in Edit Mode in AfterHours.unity. This connects the duplicate meter's ten bars to AfterHoursFilm.meters while preserving existing references. It mounts an opaque URP Unlit ON AIR sign face on the existing sign housing. The original TextMesh remains referenced but hidden, and the recording indicator and screen UI still change at the original recording trigger. The physical lettering stays ON AIR throughout so it can be seen during the door approach. No furniture, camera, or existing lights are repositioned. The new plate is not baked geometry. Save and test in Play Mode, then validate submission. Unity must import and compile locally.
