using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Catalog
{
    /// <summary>
    /// Card de um móvel no catálogo. O arraste começa no pointer down e termina
    /// quando o pointer é solto, mesmo que o ray já esteja fora do Canvas.
    /// </summary>
    public class FurnitureCatalogItem : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image previewImage;
        public TMP_Text titleText;

        private CatalogMenuController _menu;
        private FurnitureCatalogEntry _entry;
        private bool _pressed;

        public void Bind(FurnitureCatalogEntry entry, CatalogMenuController menu)
        {
            _entry = entry;
            _menu = menu;

            if (titleText != null) titleText.text = entry != null ? entry.displayName : "Móvel";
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
            _menu.BeginFurnitureDrag(_entry);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            _menu?.EndFurnitureDrag();
        }

        private void OnDisable()
        {
            // O menu pode ser ocultado durante o arraste. O controller de colocação
            // continua ativo e finaliza a operação quando o gatilho for solto.
            _pressed = false;
        }
    }
}
