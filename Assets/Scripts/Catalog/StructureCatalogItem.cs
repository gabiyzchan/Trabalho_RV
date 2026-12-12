using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Catalog
{
    public class StructureCatalogItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image previewImage;
        public TMP_Text titleText;

        private CatalogMenuController _menu;
        private StructureCatalogEntry _entry;
        private bool _pressed;

        public void Bind(StructureCatalogEntry entry, CatalogMenuController menu)
        {
            _entry = entry;
            _menu = menu;
            if (titleText != null) titleText.text = entry != null ? entry.displayName : "Estrutura";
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
            _menu.BeginStructureDrag(_entry);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            _menu.EndStructureDrag();
        }

        private void OnDisable()
        {
            _pressed = false;
        }
    }
}
