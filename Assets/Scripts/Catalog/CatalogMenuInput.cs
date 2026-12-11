using UnityEngine;
using UnityEngine.InputSystem;

namespace Catalog
{
    /// <summary>
    /// Ações de abertura/fechamento do catálogo. As bindings padrão aceitam o
    /// botão de menu e o clique do thumbstick esquerdo, além da tecla M no simulador.
    /// </summary>
    public class CatalogMenuInput : MonoBehaviour
    {
        public InputAction toggleMenuAction;

        private CatalogMenuController _menu;

        private void Awake()
        {
            _menu = GetComponent<CatalogMenuController>();
            EnsureAction();
        }

        private void OnEnable()
        {
            EnsureAction();
            toggleMenuAction.started += OnToggleMenu;
            toggleMenuAction.Enable();
        }

        private void OnDisable()
        {
            if (toggleMenuAction == null) return;
            toggleMenuAction.started -= OnToggleMenu;
            toggleMenuAction.Disable();
        }

        private void OnToggleMenu(InputAction.CallbackContext context)
        {
            _menu?.ToggleMenu();
        }

        private void EnsureAction()
        {
            if (toggleMenuAction != null && toggleMenuAction.bindings.Count > 0) return;

            toggleMenuAction = new InputAction("ToggleCatalogMenu", InputActionType.Button);
            toggleMenuAction.AddBinding("<XRController>{LeftHand}/menuButton");
            toggleMenuAction.AddBinding("<XRController>{LeftHand}/thumbstickClicked");
            toggleMenuAction.AddBinding("<Keyboard>/m");
        }
    }
}
