using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Catalog
{
    /// <summary>
    /// Card de uma planta. O arraste começa ao pressionar o card e termina
    /// quando o gatilho é solto, igual ao fluxo dos móveis.
    /// </summary>
    public class BlueprintCatalogItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image previewImage;
        public TMP_Text titleText;

        private CatalogMenuController _menu;
        private BlueprintCatalogEntry _entry;
        private bool _pressed;

        public void Bind(BlueprintCatalogEntry entry, CatalogMenuController menu)
        {
            _entry = entry;
            _menu = menu;

            if (titleText != null) titleText.text = entry != null ? entry.displayName : "Planta";
            if (previewImage != null)
            {
                previewImage.sprite = entry != null ? entry.previewSprite : null;
                previewImage.enabled = previewImage.sprite != null;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_entry == null || _menu == null) return;
            _pressed = true;
            _menu.BeginBlueprintPlacement(_entry);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            _menu?.EndBlueprintPlacement();
        }

        private void OnDisable()
        {
            // Ocultar a janela durante o arraste não deve cancelar a prévia.
            _pressed = false;
        }
    }
}
