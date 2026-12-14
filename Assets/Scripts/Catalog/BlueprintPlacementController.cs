using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Arrasta, posiciona e gira a prévia da planta no chão antes de soltar o gatilho.
    /// </summary>
    public class BlueprintPlacementController : MonoBehaviour
    {
        [Header("Referências")]
        public CatalogPlacementRay placementRay;
        public BlueprintRuntimeController runtimeController;
        public CatalogMenuController menu;
        public Transform previewParent;
        public Material outlineMaterial;

        [Header("Input")]
        public InputAction rotateAction;
        public InputAction releaseAction;
        public InputAction cancelAction;

        [Header("Comportamento")]
        public float rotationSpeed = 90f;
        public float surfaceOffset = 0.01f;
        public float outlineWidth = 0.025f;

        private BlueprintCatalogEntry _entry;
        private string _jsonText;
        private GameObject _preview;
        private LineRenderer _outline;
        private Vector2[] _footprint;
        private bool _active;
        private bool _validPosition;
        private float _rotationY;
        private PlantaPlacementSurface _lastSurface;
        private Material _generatedOutlineMaterial;

        public bool IsPlacing => _active;
        public bool HasValidPosition => _validPosition;

        private void Awake()
        {
            EnsureActions();
        }

        private void OnEnable()
        {
            EnsureActions();
            rotateAction.Enable();
            releaseAction.Enable();
            cancelAction.Enable();
        }

        private void OnDisable()
        {
            rotateAction?.Disable();
            releaseAction?.Disable();
            cancelAction?.Disable();
        }

        private void Update()
        {
            if (!_active) return;

            UpdateRotation();
            UpdatePreviewPosition();

            if (releaseAction != null && releaseAction.WasReleasedThisFrame())
            {
                EndPlacement();
                return;
            }

            if (cancelAction != null && cancelAction.WasPressedThisFrame())
            {
                CancelPlacement(true);
            }
        }

        public void BeginPlacement(BlueprintCatalogEntry entry)
        {
            CancelPlacement(false);

            if (entry == null || !TryLoadJson(entry, out _jsonText))
            {
                menu?.ShowFeedback("Esta planta não possui um JSON configurado.");
                return;
            }

            if (!BlueprintFootprintUtility.TryGetMainFloor(_jsonText, out _footprint, out _))
            {
                menu?.ShowFeedback("Não foi possível obter o piso desta planta.");
                return;
            }

            _entry = entry;
            _rotationY = 0f;
            _preview = new GameObject(entry.displayName + "_BlueprintPreview");
            _preview.transform.SetParent(previewParent, false);
            _outline = _preview.AddComponent<LineRenderer>();
            ConfigureOutline();
            BuildOutlinePoints();

            _active = true;
            _validPosition = false;
            // A confirmação acontece ao soltar o gatilho. Os botões antigos de
            // confirmar/cancelar permanecem ocultos para manter o mesmo fluxo dos móveis.
            menu?.SetPlacementControlsVisible(false);
            UpdatePreviewPosition();
        }

        /// <summary>
        /// Finaliza o arraste da planta quando o gatilho é solto.
        /// </summary>
        public void EndPlacement()
        {
            if (!_active) return;

            // Evita que o PointerUp prematuro da UI confirme enquanto o gatilho ainda está pressionado.
            if (releaseAction != null && releaseAction.IsPressed()) return;

            if (!_validPosition)
            {
                menu?.ShowFeedback("A área da planta não cabe neste local.");
                CancelPlacement(false);
                return;
            }

            if (runtimeController == null || _entry == null)
            {
                menu?.ShowFeedback("O gerenciador de plantas não está configurado.");
                CancelPlacement(false);
                return;
            }

            if (!runtimeController.Commit(_jsonText, _preview.transform.position, _rotationY))
            {
                menu?.ShowFeedback("Não foi possível gerar a planta. Verifique o Console.");
                CancelPlacement(false);
                return;
            }

            menu?.ShowFeedback("Planta adicionada.");
            CancelPlacement(false);
        }

        // Mantido para compatibilidade com botões/UI antigos.
        public void ConfirmPlacement()
        {
            if (!_active) return;
            bool wasPressed = releaseAction != null && releaseAction.IsPressed();
            if (wasPressed) releaseAction.Disable();
            EndPlacement();
            if (wasPressed) releaseAction.Enable();
        }

        public void CancelPlacement(bool showMessage)
        {
            if (!_active && _preview == null) return;

            _active = false;
            _validPosition = false;
            _entry = null;
            _jsonText = null;
            _footprint = null;
            _lastSurface = null;
            menu?.SetPlacementControlsVisible(false);

            if (_preview != null)
            {
                Destroy(_preview);
                _preview = null;
            }

            _outline = null;
            menu?.RestoreMenuAfterPlacement();
            if (showMessage) menu?.ShowFeedback("Operação cancelada.");
        }

        private void UpdatePreviewPosition()
        {
            if (_preview == null || placementRay == null) return;

            if (!placementRay.TryGetHit(out RaycastHit hit))
            {
                _validPosition = false;
                SetOutlineColor(false);
                return;
            }

            _lastSurface = hit.collider != null ? hit.collider.GetComponentInParent<PlantaPlacementSurface>() : null;
            _preview.transform.position = hit.point + Vector3.up * surfaceOffset;
            _preview.transform.rotation = Quaternion.Euler(0f, _rotationY, 0f);

            // Superfície da planta: valida que o footprint cabe dentro dela.
            // Chão plano (sem superfície da planta, inclusive o piso inicial da cena):
            // aceita desde que a normal aponte para cima.
            bool plantaSurface = _lastSurface != null && _lastSurface.acceptsBlueprints && hit.collider != null;
            bool flatGround = Vector3.Dot(hit.normal.normalized, Vector3.up) > 0.85f;

            if (plantaSurface)
            {
                bool insideSurface = IsFootprintInsideSurface(hit.collider.bounds);
                bool blocked = insideSurface && HasBlockingOverlap();
                _validPosition = insideSurface && !blocked;
            }
            else
            {
                _validPosition = flatGround && !HasBlockingOverlap();
            }

            SetOutlineColor(_validPosition);
        }

        private bool IsFootprintInsideSurface(Bounds surfaceBounds)
        {
            if (_footprint == null || _preview == null) return false;

            foreach (Vector2 point in _footprint)
            {
                Vector3 worldPoint = _preview.transform.TransformPoint(new Vector3(point.x, 0f, point.y));
                if (worldPoint.x < surfaceBounds.min.x || worldPoint.x > surfaceBounds.max.x ||
                    worldPoint.z < surfaceBounds.min.z || worldPoint.z > surfaceBounds.max.z)
                {
                    return false;
                }
            }

            return true;
        }

        private bool HasBlockingOverlap()
        {
            if (_preview == null || _footprint == null || _footprint.Length < 3) return true;

            Bounds localBounds = BlueprintFootprintUtility.GetBounds(_footprint);
            Vector3 worldCenter = _preview.transform.TransformPoint(localBounds.center);
            Vector3 halfExtents = localBounds.extents + Vector3.one * 0.005f;
            Collider[] hits = Physics.OverlapBox(worldCenter, halfExtents, _preview.transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit == null) continue;
                if (hit.transform.IsChildOf(_preview.transform)) continue;
                if (hit.GetComponentInParent<PlantaPlacementSurface>() != null) continue;
                if (runtimeController != null && runtimeController.CurrentRoot != null &&
                    hit.transform.IsChildOf(runtimeController.CurrentRoot)) continue;
                return true;
            }

            return false;
        }

        private void UpdateRotation()
        {
            if (rotateAction == null || _preview == null) return;

            Vector2 input = rotateAction.ReadValue<Vector2>();
            if (Mathf.Abs(input.x) < 0.1f) return;

            _rotationY = Mathf.Repeat(_rotationY + input.x * rotationSpeed * Time.deltaTime, 360f);
        }

        private void ConfigureOutline()
        {
            _outline.useWorldSpace = false;
            _outline.loop = true;
            _outline.widthMultiplier = outlineWidth;
            _outline.positionCount = _footprint.Length;
            _outline.numCornerVertices = 2;
            _outline.numCapVertices = 2;
            _outline.material = outlineMaterial != null ? outlineMaterial : GetOrCreateOutlineMaterial();
        }

        private void BuildOutlinePoints()
        {
            for (int i = 0; i < _footprint.Length; i++)
            {
                Vector2 point = _footprint[i];
                _outline.SetPosition(i, new Vector3(point.x, 0f, point.y));
            }
        }

        private void SetOutlineColor(bool valid)
        {
            if (_outline == null) return;
            Color color = valid ? new Color(0.2f, 1f, 0.35f, 1f) : new Color(1f, 0.15f, 0.15f, 1f);
            _outline.startColor = color;
            _outline.endColor = color;
        }

        private Material GetOrCreateOutlineMaterial()
        {
            if (_generatedOutlineMaterial != null) return _generatedOutlineMaterial;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");
            _generatedOutlineMaterial = new Material(shader) { name = "CatalogBlueprintOutline" };
            return _generatedOutlineMaterial;
        }

        private static bool TryLoadJson(BlueprintCatalogEntry entry, out string json)
        {
            json = null;
            if (entry == null) return false;
            if (entry.jsonAsset != null)
            {
                json = entry.jsonAsset.text;
                return !string.IsNullOrWhiteSpace(json);
            }

            string configuredPath = entry.jsonPath;
            if (string.IsNullOrEmpty(configuredPath) && entry.id == "planta_teste")
            {
                configuredPath = "Assets/StreamingAssets/planta_teste.json";
            }

            if (string.IsNullOrEmpty(configuredPath)) return false;

            string path;
            if (Path.IsPathRooted(configuredPath))
            {
                path = configuredPath;
            }
            else if (configuredPath.StartsWith("Assets/", System.StringComparison.OrdinalIgnoreCase))
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                path = Path.Combine(projectRoot, configuredPath);
            }
            else
            {
                path = Path.Combine(Application.dataPath, configuredPath);
            }

            if (!File.Exists(path))
            {
                Debug.LogWarning("[BlueprintPlacementController] JSON não encontrado: " + path);
                return false;
            }

            json = File.ReadAllText(path);
            return !string.IsNullOrWhiteSpace(json);
        }

        private void EnsureActions()
        {
            if (rotateAction == null)
            {
                rotateAction = new InputAction("RotateBlueprint", InputActionType.Value);
                rotateAction.AddBinding("<XRController>{LeftHand}/thumbstick");
                rotateAction.AddBinding("<XRController>{RightHand}/thumbstick");
                rotateAction.AddCompositeBinding("2DVector")
                    .With("Left", "<Keyboard>/leftArrow")
                    .With("Right", "<Keyboard>/rightArrow");
            }

            if (releaseAction == null)
            {
                releaseAction = new InputAction("ReleaseBlueprintDrag", InputActionType.Button);
                releaseAction.AddBinding("<XRController>{LeftHand}/trigger");
                releaseAction.AddBinding("<XRController>{RightHand}/trigger");
                releaseAction.AddBinding("<Keyboard>/space");
            }

            if (cancelAction == null)
            {
                cancelAction = new InputAction("CancelBlueprint", InputActionType.Button);
                cancelAction.AddBinding("<XRController>{LeftHand}/grip");
                cancelAction.AddBinding("<XRController>{RightHand}/grip");
                cancelAction.AddBinding("<Keyboard>/escape");
            }
        }
    }
}
