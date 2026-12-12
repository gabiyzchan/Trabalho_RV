using UnityEngine;
using UnityEngine.InputSystem;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Seleção e exclusão inicial de elementos da planta durante o runtime.
    /// A edição por alças e o painel de propriedades serão adicionados depois.
    /// </summary>
    public class PlantaElementEditorController : MonoBehaviour
    {
        public CatalogPlacementRay placementRay;
        public CatalogMenuController menu;
        public InputAction deleteAction;
        public InputAction selectionAction;
        public InputAction moveAction;
        public InputAction rotateAction;
        public PlantaElementInspectorUI inspector;
        public float moveSpeed = 1f;
        public float rotateSpeed = 90f;
        public Color selectionColor = new Color(0.1f, 0.85f, 1f, 1f);

        private PlantaEditableDocument _document;
        private PlantaElementHandle _selected;
        private bool _editing;
        private bool _transformLocked;
        private bool _transformSession;
        private Vector3 _transformStartPosition;
        private Quaternion _transformStartRotation;
        private readonly PlantaEditHistory _history = new PlantaEditHistory();

        public bool IsEditing => _editing;
        public PlantaElementHandle Selected => _selected;

        private void Awake()
        {
            EnsureAction();
        }

        private void OnEnable()
        {
            EnsureAction();
            deleteAction.Enable();
            selectionAction.Enable();
            moveAction.Enable();
            rotateAction.Enable();
        }

        private void OnDisable()
        {
            deleteAction?.Disable();
            selectionAction?.Disable();
            moveAction?.Disable();
            rotateAction?.Disable();
            ClearSelection();
        }

        private void Update()
        {
            if (!_editing) return;

            if (_document == null || !_document.IsInitialized)
            {
                _document = FindFirstObjectByType<PlantaEditableDocument>();
            }

            UpdateSelectionFromRay();
            UpdateSelectedTransform();
            if (deleteAction != null && deleteAction.WasPressedThisFrame())
            {
                DeleteSelected();
            }
        }

        public void EnterEditMode()
        {
            _document = FindFirstObjectByType<PlantaEditableDocument>();
            if (_document == null)
            {
                menu?.ShowFeedback("Nenhuma planta editável foi gerada.");
                return;
            }

            _editing = true;
            menu?.ShowFeedback("Aponte para um elemento e pressione o gatilho para selecionar.");
        }

        public void ExitEditMode()
        {
            _editing = false;
            ClearSelection();
            if (_transformLocked)
            {
                menu?.locomotionLock?.EndLock();
                _transformLocked = false;
            }
        }

        public void ApplyInspectorValues(float height, float thickness, float elevation)
        {
            if (_selected == null) return;

            if (_selected.wallData != null)
            {
                _selected.wallData.height = Mathf.Max(0.05f, height);
                _selected.wallData.thickness = Mathf.Max(0.01f, thickness);
                _selected.wallData.elevation = elevation;
                if (_selected.wallData.type == "solid" || _selected.wallData.type == "half_wall" || _selected.wallData.type == "glass_wall")
                {
                    foreach (var visual in _selected.visualObjects)
                    {
                        if (visual == null) continue;
                        Vector3 scale = visual.transform.localScale;
                        visual.transform.localScale = new Vector3(_selected.wallData.thickness, _selected.wallData.height, scale.z);
                        Vector3 local = visual.transform.localPosition;
                        local.y = _selected.wallData.elevation + _selected.wallData.height * 0.5f;
                        visual.transform.localPosition = local;
                    }
                }
            }
            else if (_selected.floorData != null)
            {
                _selected.floorData.thickness = Mathf.Max(0.01f, thickness);
                _selected.floorData.elevation = elevation;
            }

            Physics.SyncTransforms();
            menu?.ShowFeedback("Propriedades aplicadas.");
            inspector?.Bind(_selected);
        }

        public void DeleteSelected()
        {
            if (_selected == null || _document == null)
            {
                menu?.ShowFeedback("Nenhum elemento selecionado.");
                return;
            }

            string id = _selected.elementId;
            if (_document.DeleteElement(id))
            {
                _selected = null;
                menu?.ShowFeedback("Elemento removido.");
            }
        }

        private void UpdateSelectionFromRay()
        {
            if (placementRay == null || _document == null) return;
            if (selectionAction == null || !selectionAction.WasPressedThisFrame()) return;
            if (!placementRay.TryGetHit(out RaycastHit hit)) return;

            PlantaElementHandle handle = _document.FindHandleForCollider(hit.collider);
            if (handle == null || handle == _selected) return;

            ClearSelection();
            _selected = handle;
            SetHighlight(_selected, true);
            inspector?.Bind(_selected);
        }

        private void UpdateSelectedTransform()
        {
            Vector2 move = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector2 rotate = rotateAction != null ? rotateAction.ReadValue<Vector2>() : Vector2.zero;
            bool transforming = _selected != null && (move.sqrMagnitude > 0.01f || Mathf.Abs(rotate.x) > 0.1f);

            if (transforming && !_transformSession && _selected != null)
            {
                _transformSession = true;
                _transformStartPosition = _selected.transform.position;
                _transformStartRotation = _selected.transform.rotation;
            }
            else if (!transforming && _transformSession)
            {
                FinishTransformSession();
            }

            if (transforming && !_transformLocked)
            {
                menu?.locomotionLock?.BeginLock();
                _transformLocked = true;
            }
            else if (!transforming && _transformLocked)
            {
                menu?.locomotionLock?.EndLock();
                _transformLocked = false;
            }

            if (_selected == null) return;
            if (move.sqrMagnitude > 0.01f)
            {
                _selected.transform.position += new Vector3(move.x, 0f, move.y) * moveSpeed * Time.deltaTime;
            }

            if (Mathf.Abs(rotate.x) > 0.1f)
            {
                _selected.transform.Rotate(Vector3.up, rotate.x * rotateSpeed * Time.deltaTime, Space.World);
            }

            if (transforming) Physics.SyncTransforms();
        }

        public void Undo()
        {
            FinishTransformSession();
            if (_history.Undo()) menu?.ShowFeedback("Ação desfeita.");
        }

        public void Redo()
        {
            FinishTransformSession();
            if (_history.Redo()) menu?.ShowFeedback("Ação refeita.");
        }

        private void FinishTransformSession()
        {
            if (!_transformSession) return;
            _transformSession = false;
            if (_selected != null)
            {
                _history.PushTransform(_selected.transform, _transformStartPosition, _transformStartRotation);
            }
        }

        private void ClearSelection()
        {
            FinishTransformSession();
            SetHighlight(_selected, false);
            _selected = null;
            inspector?.Bind(null);
        }

        private void SetHighlight(PlantaElementHandle handle, bool active)
        {
            if (handle == null) return;
            foreach (var visual in handle.visualObjects)
            {
                if (visual == null) continue;
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    if (!active)
                    {
                        renderer.SetPropertyBlock(null);
                        continue;
                    }

                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    block.SetColor("_Color", selectionColor);
                    block.SetColor("_BaseColor", selectionColor);
                    renderer.SetPropertyBlock(block);
                }
            }
        }

        private void EnsureAction()
        {
            if (deleteAction != null && deleteAction.bindings.Count > 0) return;

            deleteAction = new InputAction("DeletePlantaElement", InputActionType.Button);
            deleteAction.AddBinding("<XRController>{LeftHand}/grip");
            deleteAction.AddBinding("<XRController>{RightHand}/grip");
            deleteAction.AddBinding("<Keyboard>/delete");

            selectionAction = new InputAction("SelectPlantaElement", InputActionType.Button);
            selectionAction.AddBinding("<XRController>{LeftHand}/trigger");
            selectionAction.AddBinding("<XRController>{RightHand}/trigger");
            selectionAction.AddBinding("<Keyboard>/enter");

            moveAction = new InputAction("MovePlantaElement", InputActionType.Value);
            moveAction.AddBinding("<XRController>{LeftHand}/thumbstick");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            rotateAction = new InputAction("RotatePlantaElement", InputActionType.Value);
            rotateAction.AddBinding("<XRController>{RightHand}/thumbstick");
            rotateAction.AddCompositeBinding("2DVector")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
        }
    }
}
