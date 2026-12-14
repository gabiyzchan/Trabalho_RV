using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Catalog
{
    /// <summary>
    /// Card de uma textura na aba Editar. Ao clicar, aplica a textura ao
    /// elemento atualmente selecionado.
    /// </summary>
    public class TextureCatalogItem : MonoBehaviour, IPointerClickHandler
    {
        public Image previewImage;
        public TMP_Text titleText;

        private CatalogMenuController _menu;
        private TextureCatalogEntry _entry;

        public void Bind(TextureCatalogEntry entry, CatalogMenuController menu)
        {
            _entry = entry;
            _menu = menu;
            if (titleText != null) titleText.text = entry != null ? entry.displayName : "Textura";
            if (previewImage != null)
            {
                previewImage.sprite = entry != null ? entry.previewSprite : null;
                previewImage.enabled = previewImage.sprite != null;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_entry == null || _menu == null) return;
            _menu.ApplyTextureToSelection(_entry);
        }
    }
}
