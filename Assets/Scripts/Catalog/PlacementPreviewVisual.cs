using UnityEngine;

namespace Catalog
{
    /// <summary>
    /// Feedback visual simples para prévias de colocação. Usa MaterialPropertyBlock
    /// para não alterar os materiais compartilhados dos modelos.
    /// </summary>
    public class PlacementPreviewVisual : MonoBehaviour
    {
        public Color validColor = new Color(0.25f, 1f, 0.35f, 0.65f);
        public Color invalidColor = new Color(1f, 0.2f, 0.2f, 0.65f);

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
        }

        public void SetValid(bool valid)
        {
            Color color = valid ? validColor : invalidColor;
            if (_renderers == null) return;

            foreach (var renderer in _renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(_block);
                _block.SetColor("_Color", color);
                _block.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(_block);
            }
        }
    }
}
