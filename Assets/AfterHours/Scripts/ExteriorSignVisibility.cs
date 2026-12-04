using UnityEngine;

namespace AfterHours
{
    // Legacy TextMesh font shaders can render through walls. Keep exterior signage exterior-only.
    public sealed class ExteriorSignVisibility : MonoBehaviour
    {
        public Camera filmCamera;
        public Renderer[] signs;
        void LateUpdate()
        {
            if (filmCamera == null || signs == null) return;
            bool outside = filmCamera.transform.position.z < -4.05f;
            foreach (Renderer sign in signs)
                if (sign != null) sign.enabled = outside;
        }
    }
}
