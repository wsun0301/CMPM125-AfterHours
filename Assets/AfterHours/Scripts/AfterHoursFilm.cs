using UnityEngine;
using UnityEngine.UI;

namespace AfterHours
{
    public sealed class AfterHoursFilm : MonoBehaviour
    {
        public Camera filmCamera;
        public EnvironmentPreview.Shot[] shots;
        public Transform entranceDoor, boothDoor;
        public Transform[] meters;
        public Renderer recordingLamp;
        public Text recordingLabel;
        public TextMesh onAir;
        public Light microphoneKey;
        public AudioSource effects, sessionMusic;
        public AudioClip doorSound;
        public CanvasGroup titleScreen, endScreen, fade;
        public Button startButton, replayButton;
        public Text chapter;
        public float entryOpenAt = 4.4f, boothOpenAt = 21f, recordAt = 28f;
        private int index;
        private float shotTime, total;
        private bool running, entrySound, boothSound, recording;
        private MaterialPropertyBlock lampBlock;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            lampBlock = new MaterialPropertyBlock();
            startButton.onClick.AddListener(Begin);
            replayButton.onClick.AddListener(Begin);
            ResetFilm();
            SetPanel(titleScreen, true);
        }
        static void SetPanel(CanvasGroup panel, bool visible)
        {
            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }
        void ResetFilm()
        {
            running = false; index = 0; shotTime = 0f; total = 0f;
            entrySound = boothSound = recording = false;
            if (sessionMusic != null) sessionMusic.Stop();
            if (entranceDoor != null) entranceDoor.localRotation = Quaternion.identity;
            if (boothDoor != null) boothDoor.localRotation = Quaternion.identity;
            if (microphoneKey != null) microphoneKey.intensity = 0f;
            SetRecord(false);
            UpdateMeters(0f);
            PlaceCamera(0f);
            SetPanel(endScreen, false);
            fade.alpha = 0f;
            chapter.text = "";
        }
        public void Begin()
        {
            if (shots == null || shots.Length == 0) return;
            ResetFilm(); SetPanel(titleScreen, false); running = true;
        }
        void Update()
        {
            if (!running) return;
            float dt = Time.deltaTime;
            total += dt; shotTime += dt;
            AnimateDoor(entranceDoor, entryOpenAt, ref entrySound);
            AnimateDoor(boothDoor, boothOpenAt, ref boothSound);
            if (!recording && total >= recordAt)
            {
                recording = true; SetRecord(true);
                if (sessionMusic != null) sessionMusic.Play();
            }
            if (microphoneKey != null) microphoneKey.intensity = Mathf.MoveTowards(microphoneKey.intensity, recording ? 5f : 0f, dt * 3f);
            UpdateMeters(total);
            float duration = Mathf.Max(.1f, shots[index].seconds);
            if (shotTime >= duration)
            {
                if (index == shots.Length - 1)
                {
                    running = false; chapter.text = ""; fade.alpha = 0f;
                    SetPanel(endScreen, true); return;
                }
                shotTime -= duration; index++;
                duration = Mathf.Max(.1f, shots[index].seconds);
            }
            PlaceCamera(Mathf.Clamp01(shotTime / duration));
            // Short fades hide hard cuts without interrupting the moving shots.
            fade.alpha = Mathf.Max(1f - shotTime / .22f, 1f - (duration - shotTime) / .22f);
            fade.alpha = Mathf.Clamp01(fade.alpha);
            chapter.text = index <= 1 ? "01  /  ARRIVAL" : index <= 4 ? "02  /  CONTROL" : "03  /  LIVE ROOM";
        }
        void AnimateDoor(Transform pivot, float at, ref bool sounded)
        {
            if (pivot == null) return;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((total-at)/1.35f));
            pivot.localRotation = Quaternion.Euler(0f, 90f*t, 0f);
            if (!sounded && total >= at)
            {
                sounded = true;
                if (effects != null && doorSound != null) effects.PlayOneShot(doorSound,.6f);
            }
        }
        void SetRecord(bool active)
        {
            if (onAir != null) { onAir.text = active ? "ON AIR" : "STANDBY"; onAir.color = active ? new Color(1f,.28f,.22f) : new Color(.5f,.5f,.5f); }
            if (recordingLabel != null) recordingLabel.text = active ? "●  RECORDING" : "○  STANDBY";
            if (recordingLamp != null)
            {
                recordingLamp.GetPropertyBlock(lampBlock);
                lampBlock.SetColor(Emission, active ? new Color(3f,.05f,.04f) : Color.black);
                lampBlock.SetColor(BaseColor, active ? new Color(1f,.12f,.09f) : new Color(.12f,.04f,.04f));
                recordingLamp.SetPropertyBlock(lampBlock);
            }
        }
        void UpdateMeters(float t)
        {
            if (meters == null) return;
            for (int i = 0; i < meters.Length; i++)
            {
                if (meters[i] == null) continue;
                float h = running && total > 10f ? .04f + .17f * Mathf.Abs(Mathf.Sin(t * (3f + i*.17f) + i*1.37f)) : .025f;
                Vector3 s = meters[i].localScale; s.y = h; meters[i].localScale = s;
                Vector3 p = meters[i].localPosition; p.y = h*.5f; meters[i].localPosition = p;
            }
        }
        void PlaceCamera(float t)
        {
            if (filmCamera == null || shots == null || shots.Length == 0) return;
            var s = shots[index];
            filmCamera.transform.position = Vector3.Lerp(s.from,s.to,Mathf.SmoothStep(0f,1f,t));
            Vector3 d = s.target-filmCamera.transform.position;
            if (d.sqrMagnitude > .0001f) filmCamera.transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
