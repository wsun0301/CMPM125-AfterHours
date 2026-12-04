using UnityEngine;

namespace AfterHours
{
    public sealed class StormSequence : MonoBehaviour
    {
        public Camera tourCamera;
        public ParticleSystem rain, dust;
        public Light lightning, deskKey;
        public LineRenderer bolt;
        public AudioSource rainAudio, effects;
        public AudioClip thunder, equipment;
        public float deskIntensity = 4f;
        float timer, flash, thunderDelay = -1f;
        bool wasInside, firstFrame = true;

        void Start()
        {
            timer = 1.5f;
            if (rain != null && !rain.isPlaying) rain.Play();
            if (dust != null) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (lightning != null) lightning.intensity = 0f;
            if (bolt != null) bolt.enabled = false;
            if (rainAudio != null) rainAudio.Play();
            if (deskKey != null) deskKey.intensity = deskIntensity * .22f;
        }
        void Update()
        {
            if (tourCamera == null) return;
            float dt = Time.deltaTime;
            bool inside = tourCamera.transform.position.z > -3.85f;
            if (!firstFrame && inside && !wasInside)
            {
                if (dust != null) dust.Play();
                if (effects != null && equipment != null) effects.PlayOneShot(equipment, .7f);
            }
            if (!inside && wasInside)
            {
                if (dust != null) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                timer = 1.1f;
            }
            if (deskKey != null) deskKey.intensity = Mathf.MoveTowards(deskKey.intensity, inside ? deskIntensity : deskIntensity * .22f, dt * 5f);
            if (rainAudio != null) rainAudio.volume = Mathf.MoveTowards(rainAudio.volume, inside ? .10f : .48f, dt * .45f);
            if (!inside)
            {
                timer -= dt;
                if (timer <= 0f)
                {
                    timer = 5.2f;
                    flash = .48f;
                    thunderDelay = .65f;
                }
            }
            flash = Mathf.Max(0f, flash - dt);
            float power = flash > .35f || (flash > .14f && flash < .25f) ? 1f : 0f;
            if (lightning != null) lightning.intensity = power * 2.6f;
            if (bolt != null) bolt.enabled = power > 0f && !inside;
            if (thunderDelay >= 0f)
            {
                thunderDelay -= dt;
                if (thunderDelay < 0f && effects != null && thunder != null)
                    effects.PlayOneShot(thunder, inside ? .28f : .8f);
            }
            firstFrame = false;
            wasInside = inside;
        }
    }
}
