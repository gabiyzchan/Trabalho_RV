using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Catalog
{
    /// <summary>
    /// Feedback visual de hover e pressionamento dos cards do catálogo.
    /// </summary>
    public class CatalogCardHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image background;
        public Color normalColor = new Color(0.13f, 0.16f, 0.21f, 1f);
        public Color hoverColor = new Color(0.22f, 0.36f, 0.5f, 1f);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (background != null) background.color = hoverColor;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (background != null) background.color = normalColor;
        }
    }
}
