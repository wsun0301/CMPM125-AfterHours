using UnityEngine;
namespace AfterHours
{
    [RequireComponent(typeof(Camera))]
    public sealed class EnvironmentPreview : MonoBehaviour
    {
        [System.Serializable] public struct Shot
        {
            public Vector3 from, to, target;
            public float seconds;
            public Shot(Vector3 a, Vector3 b, Vector3 c, float d) { from=a; to=b; target=c; seconds=d; }
        }
        public Shot[] shots;
        public bool loop = true;
        int index; float elapsed;
        void Start() { if (shots != null && shots.Length > 0) Apply(0); }
        void Update()
        {
            if (shots == null || shots.Length == 0) return;
            elapsed += Time.deltaTime;
            float duration = Mathf.Max(.1f, shots[index].seconds);
            Apply(Mathf.Clamp01(elapsed/duration));
            if (elapsed < duration) return;
            if (index == shots.Length-1 && !loop) { enabled=false; return; }
            index=(index+1)%shots.Length; elapsed=0; Apply(0);
        }
        void Apply(float t)
        {
            Shot s=shots[index];
            transform.position=Vector3.Lerp(s.from,s.to,Mathf.SmoothStep(0,1,t));
            Vector3 d=s.target-transform.position;
            if (d.sqrMagnitude>.0001f) transform.rotation=Quaternion.LookRotation(d);
        }
    }
}
