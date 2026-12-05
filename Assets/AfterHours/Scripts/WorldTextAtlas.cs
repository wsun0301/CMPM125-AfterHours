using UnityEngine;

namespace AfterHours
{
    // Keep the dynamic legacy-font atlas bound to our depth-tested material, including after ON AIR changes text.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class WorldTextAtlas : MonoBehaviour
    {
        private TextMesh label;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Texture lastAtlas;
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");

        private void OnEnable()
        {
            label = GetComponent<TextMesh>();
            meshRenderer = GetComponent<MeshRenderer>();
            lastAtlas = null;
            Font.textureRebuilt += OnAtlasRebuilt;
            RefreshAtlas(true);
        }

        private void OnDisable() => Font.textureRebuilt -= OnAtlasRebuilt;
        private void LateUpdate() => RefreshAtlas(false);
        private void OnAtlasRebuilt(Font font)
        {
            if (label != null && label.font == font) RefreshAtlas(true);
        }

        public void RefreshAtlas(bool force = true)
        {
            if (label == null) label = GetComponent<TextMesh>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (label == null || label.font == null || meshRenderer == null) return;
            Material fontMaterial = label.font.material;
            Texture atlas = fontMaterial == null ? null : fontMaterial.mainTexture;
            if (atlas == null || (!force && atlas == lastAtlas)) return;
            if (block == null) block = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(block);
            block.SetTexture(MainTex, atlas);
            meshRenderer.SetPropertyBlock(block);
            lastAtlas = atlas;
        }
    }
}
