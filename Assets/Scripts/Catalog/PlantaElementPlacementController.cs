using UnityEngine;
using UnityEngine.InputSystem;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Colocação inicial de estruturas fixas do catálogo. A estrutura usa as
    /// dimensões informadas no menu e uma prévia que acompanha o ray.
    /// </summary>
    public class PlantaElementPlacementController : MonoBehaviour
    {
        public CatalogPlacementRay placementRay;
        public CatalogMenuController menu;
        public Transform previewParent;
        public InputAction releaseAction;
        public InputAction rotateAction;
        public float rotationSpeed = 90f;
        public float surfaceOffset = 0.002f;

        private StructureCatalogEntry _entry;
        private GameObject _preview;
        private bool _placing;
        private bool _valid;
        private float _rotationY;
        private float _length;
        private float _width;
        private float _height;
        private RaycastHit _lastHit;
        private PlantaPlacementSurface _lastSurface;

        public bool IsPlacing => _placing;

        private void Awake() => EnsureActions();

        private void OnEnable()
        {
            EnsureActions();
            releaseAction.Enable();
            rotateAction.Enable();
        }

        private void OnDisable()
        {
            releaseAction?.Disable();
            rotateAction?.Disable();
        }

        private void Update()
        {
            if (!_placing) return;

            Vector2 rotation = rotateAction.ReadValue<Vector2>();
            if (Mathf.Abs(rotation.x) > 0.1f)
                _rotationY = Mathf.Repeat(_rotationY + rotation.x * rotationSpeed * Time.deltaTime, 360f);

            UpdatePreview();

            if (releaseAction.WasReleasedThisFrame()) EndPlacement();
        }

        public void BeginPlacement(StructureCatalogEntry entry, float length, float width, float height)
        {
            CancelPlacement();
            if (entry == null)
            {
                menu?.ShowFeedback("Estrutura inválida.");
                return;
            }

            _entry = entry;
            _length = Mathf.Max(0.05f, length);
            _width = Mathf.Max(0.05f, width);
            _height = Mathf.Max(0.05f, height);
            _rotationY = 0f;
            _preview = CreatePreview(entry);
            _placing = _preview != null;
            _valid = false;
            UpdatePreview();
        }

        public void EndPlacement()
        {
            if (!_placing || releaseAction.IsPressed()) return;

            if (!_valid)
            {
                menu?.ShowFeedback("A estrutura precisa ser colocada sobre uma superfície válida.");
                CancelPlacement();
                return;
            }

            EnablePreviewPhysics(_preview);
            ClearPreviewVisual(_preview);
            _preview.name = _entry.displayName;

            // Marca a estrutura para que o modo Editar possa selecioná-la e trocar textura.
            var placed = _preview.AddComponent<PlacedStructure>();
            placed.elementType = _entry.elementType;
            placed.materialName = _entry.material;

            menu?.ShowFeedback(_entry.displayName + " adicionada.");
            _preview = null;
            _entry = null;
            _placing = false;
            _valid = false;
            _lastSurface = null;
        }

        public void CancelPlacement(bool showMessage = false)
        {
            if (_preview != null) Destroy(_preview);
            _preview = null;
            _entry = null;
            _placing = false;
            _valid = false;
            _lastSurface = null;
            menu?.RestoreMenuAfterPlacement();
            if (showMessage) menu?.ShowFeedback("Construção cancelada.");
        }

        private GameObject CreatePreview(StructureCatalogEntry entry)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = entry.displayName + "_StructurePreview";
            if (previewParent != null) go.transform.SetParent(previewParent, false);

            foreach (var collider in go.GetComponentsInChildren<Collider>()) collider.enabled = false;

            // Já nasce com o tamanho e numa posição visível à frente, mesmo antes de
            // o ray encontrar uma superfície (evita a prévia "sumir" no primeiro frame).
            go.transform.localScale = GetSize();
            Camera cam = placementRay != null && placementRay.fallbackCamera != null
                ? placementRay.fallbackCamera
                : Camera.main;
            if (cam != null)
            {
                go.transform.position = cam.transform.position + cam.transform.forward * 2f;
            }

            var visual = go.AddComponent<PlacementPreviewVisual>();
            visual.SetValid(false);
            return go;
        }

        private void UpdatePreview()
        {
            if (_preview == null || placementRay == null) return;
            if (!placementRay.TryGetHit(out RaycastHit hit))
            {
                _valid = false;
                SetPreviewColor(false);
                return;
            }

            _lastHit = hit;
            _lastSurface = hit.collider != null ? hit.collider.GetComponentInParent<PlantaPlacementSurface>() : null;
            _preview.transform.rotation = Quaternion.Euler(0f, _rotationY, 0f);
            _preview.transform.localScale = GetSize();
            _preview.transform.position = hit.point + Vector3.up * surfaceOffset;
            AlignBase(hit.point.y);

            // Pode colocar sobre: uma superfície da planta com orientação horizontal,
            // OU qualquer chão plano (normal apontando para cima), incluindo o piso
            // inicial da cena que não é uma PlantaPlacementSurface.
            bool plantaFloor = _lastSurface != null &&
                               _lastSurface.supportedOrientations.HasFlag(PlacementOrientationFlags.Horizontal);
            bool flatGround = Vector3.Dot(hit.normal.normalized, Vector3.up) > 0.85f;
            _valid = plantaFloor || flatGround;
            SetPreviewColor(_valid);
        }

        private Vector3 GetSize()
        {
            if (_entry == null) return Vector3.one;
            switch (_entry.elementType)
            {
                case PlantaElementType.Column:
                    return new Vector3(_width, _height, _length);
                case PlantaElementType.Floor:
                case PlantaElementType.Landing:
                    return new Vector3(_length, _height, _width);
                default:
                    return new Vector3(_width, _height, _length);
            }
        }

        private void AlignBase(float surfaceY)
        {
            Renderer renderer = _preview.GetComponent<Renderer>();
            if (renderer == null) return;
            _preview.transform.position += Vector3.up * (surfaceY - renderer.bounds.min.y + surfaceOffset);
        }

        private void SetPreviewColor(bool valid)
        {
            var visual = _preview != null ? _preview.GetComponent<PlacementPreviewVisual>() : null;
            visual?.SetValid(valid);
        }

        private static void ClearPreviewVisual(GameObject structure)
        {
            foreach (var renderer in structure.GetComponentsInChildren<Renderer>(true))
            {
                renderer.SetPropertyBlock(null);
            }

            var previewVisual = structure.GetComponent<PlacementPreviewVisual>();
            if (previewVisual != null) Destroy(previewVisual);
        }

        private static void EnablePreviewPhysics(GameObject structure)
        {
            foreach (var collider in structure.GetComponentsInChildren<Collider>(true)) collider.enabled = true;
        }

        private void EnsureActions()
        {
            if (releaseAction == null)
            {
                releaseAction = new InputAction("ReleaseStructure", InputActionType.Button);
                releaseAction.AddBinding("<XRController>{LeftHand}/trigger");
                releaseAction.AddBinding("<XRController>{RightHand}/trigger");
                releaseAction.AddBinding("<Keyboard>/space");
            }

            if (rotateAction == null)
            {
                rotateAction = new InputAction("RotateStructure", InputActionType.Value);
                rotateAction.AddBinding("<XRController>{LeftHand}/thumbstick");
                rotateAction.AddBinding("<XRController>{RightHand}/thumbstick");
                rotateAction.AddCompositeBinding("2DVector")
                    .With("Left", "<Keyboard>/leftArrow")
                    .With("Right", "<Keyboard>/rightArrow");
            }
        }
    }
}
