using UnityEngine;
using UnityEngine;
using UnityEngine.InputSystem;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Controla o arraste de um móvel do card da UI até uma superfície do mundo.
    /// A prévia é descartada quando a posição não é válida.
    /// </summary>
    public class FurniturePlacementController : MonoBehaviour
    {
        [Header("Referências")]
        public CatalogPlacementRay placementRay;
        public CatalogMenuController menu;
        public Transform previewParent;

        [Header("Colocação")]
        public float surfaceOffset = 0.002f;
        public bool rejectOverlaps = true;

        [Header("Input opcional de soltura")]
        [Tooltip("Usado como fallback caso o pointer up da UI não seja recebido quando o ray sai do Canvas.")]
        public InputAction releaseAction;

        [Header("Rotação durante o arraste")]
        public InputAction rotateAction;
        public float rotationSpeed = 90f;

        private FurnitureCatalogEntry _entry;
        private GameObject _preview;
        private bool _dragging;
        private bool _validPosition;
        private float _rotationY;
        private float _dragStartTime;
        private PlacementOrientationFlags _activeFace;
        private RaycastHit _lastHit;
        private PlantaPlacementSurface _lastSurface;

        public bool IsDragging => _dragging;
        public bool HasValidPosition => _validPosition;

        private void Awake()
        {
            EnsureReleaseAction();
            EnsureRotationAction();
        }

        private void OnEnable()
        {
            EnsureReleaseAction();
            EnsureRotationAction();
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
            if (_dragging)
            {
                UpdateRotation();
                UpdatePreview();
                if (releaseAction != null && releaseAction.WasReleasedThisFrame())
                {
                    EndDrag();
                }
            }
        }

        public void BeginDrag(FurnitureCatalogEntry entry)
        {
            CancelDrag();

            if (entry == null || entry.furniturePrefab == null)
            {
                menu?.ShowFeedback("Este móvel não possui um prefab configurado.");
                return;
            }

            _entry = entry;
            _rotationY = entry.furniturePrefab.transform.eulerAngles.y;
            _preview = Instantiate(entry.furniturePrefab, previewParent);
            _preview.name = entry.displayName + "_PlacementPreview";
            DisableInteractionForPreview(_preview);

            var visual = _preview.GetComponent<PlacementPreviewVisual>();
            if (visual == null) visual = _preview.AddComponent<PlacementPreviewVisual>();

            _dragging = true;
            _validPosition = false;
            _dragStartTime = Time.unscaledTime;
            UpdatePreview();
        }

        public void EndDrag()
        {
            if (!_dragging) return;

            // O XR UI pode enviar PointerUp ao sair do Canvas mesmo com o gatilho
            // ainda pressionado. Nesse caso, o releaseAction será responsável por finalizar.
            if (releaseAction != null && releaseAction.IsPressed()) return;

            if (_validPosition)
            {
                CommitPreview();
            }
            else if (Time.unscaledTime - _dragStartTime >= 0.45f)
            {
                menu?.ShowFeedback("Não é possível colocar aqui. Aponte para o chão ou aperte ESC.");
            }
        }

        public void CancelDrag()
        {
            _dragging = false;
            _validPosition = false;
            _entry = null;
            _lastSurface = null;

            if (_preview != null)
            {
                Destroy(_preview);
                _preview = null;
            }

            menu?.RestoreMenuAfterPlacement();
        }

        private void UpdatePreview()
        {
            if (_preview == null || placementRay == null)
            {
                _validPosition = false;
                return;
            }

            if (!placementRay.TryGetHit(out RaycastHit hit))
            {
                _validPosition = false;
                SetPreviewColor(false);
                return;
            }

            _lastHit = hit;
            _lastSurface = hit.collider.GetComponentInParent<PlantaPlacementSurface>();
            FurnitureData furniture = _entry != null && _entry.furniturePrefab != null
                ? _entry.furniturePrefab.GetComponentInChildren<FurnitureData>()
                : null;

            PlacementOrientationFlags allowed = furniture != null
                ? furniture.placementSurface
                : PlacementOrientationFlags.Horizontal;
            bool validSurface = _lastSurface != null && furniture != null &&
                                _lastSurface.AcceptsFurniture(allowed, hit.normal, out _activeFace);

            if (_activeFace == PlacementOrientationFlags.Vertical)
            {
                Quaternion baseRotation = _entry.furniturePrefab.transform.rotation;
                Vector3 localForward = furniture.wallLocalForward.sqrMagnitude > 0.001f
                    ? furniture.wallLocalForward.normalized
                    : Vector3.forward;
                Vector3 worldForward = baseRotation * localForward;
                Quaternion wallRotation = Quaternion.FromToRotation(worldForward, hit.normal) * baseRotation;
                if (furniture.allowWallRollRotation)
                {
                    wallRotation = Quaternion.AngleAxis(_rotationY, hit.normal) * wallRotation;
                }
                _preview.transform.rotation = wallRotation;
                _preview.transform.position = hit.point + hit.normal * furniture.surfaceOffset;
            }
            else
            {
                _preview.transform.position = hit.point + Vector3.up * (furniture != null ? furniture.surfaceOffset : surfaceOffset);
                _preview.transform.rotation = Quaternion.Euler(0f, _rotationY, 0f);
                AlignPreviewBaseToSurface(hit.point.y);
            }

            bool blocked = rejectOverlaps && HasBlockingOverlap();
            _validPosition = validSurface && !blocked;
            SetPreviewColor(_validPosition);
        }

        private void CommitPreview()
        {
            if (_entry == null || _entry.furniturePrefab == null)
            {
                CancelDrag();
                return;
            }

            Vector3 position = _preview.transform.position;
            Quaternion rotation = _preview.transform.rotation;
            GameObject instance = Instantiate(_entry.furniturePrefab, position, rotation);
            instance.name = _entry.displayName;

            FloorSnapConstraint snap = instance.GetComponentInChildren<FloorSnapConstraint>();
            Rigidbody body = instance.GetComponentInChildren<Rigidbody>();

            if (body != null) body.isKinematic = true;

            if (snap != null)
            {
                snap.floorY = _lastHit.point.y;
                snap.SnapToFloor();
            }

            if (body != null) body.isKinematic = false;

            PlantaElementHandle host = _lastSurface != null
                ? (_lastSurface.elementHandle != null
                    ? _lastSurface.elementHandle
                    : _lastSurface.GetComponentInParent<PlantaElementHandle>())
                : null;
            if (host != null)
            {
                var attachment = instance.GetComponent<SurfaceMountedAttachment>();
                if (attachment == null) attachment = instance.AddComponent<SurfaceMountedAttachment>();
                attachment.Attach(host, _activeFace, _lastHit.point, _lastHit.normal);
            }

            menu?.ShowFeedback(_entry.displayName + " adicionado.");
            CancelDrag();
        }

        private void AlignPreviewBaseToSurface(float surfaceY)
        {
            Bounds bounds;
            if (!TryGetPreviewBounds(out bounds)) return;

            float delta = surfaceY - bounds.min.y + surfaceOffset;
            _preview.transform.position += Vector3.up * delta;
        }

        private bool HasBlockingOverlap()
        {
            if (_preview == null) return false;

            if (!TryGetOrientedPreviewBox(out Vector3 center, out Vector3 halfExtents))
            {
                if (!TryGetPreviewBounds(out Bounds fallbackBounds)) return true;
                center = fallbackBounds.center;
                halfExtents = fallbackBounds.extents;
            }

            halfExtents += Vector3.one * 0.005f;
            Collider[] hits = Physics.OverlapBox(center, halfExtents, _preview.transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(_preview.transform)) continue;
                if (hit.GetComponentInParent<PlantaPlacementSurface>() != null) continue;
                return true;
            }

            return false;
        }

        private bool TryGetOrientedPreviewBox(out Vector3 center, out Vector3 halfExtents)
        {
            center = default;
            halfExtents = default;
            if (_preview == null) return false;

            BoxCollider box = _preview.GetComponentInChildren<BoxCollider>(true);
            if (box == null) return false;

            center = _preview.transform.TransformPoint(box.center);
            Vector3 scaledSize = Vector3.Scale(box.size, _preview.transform.lossyScale);
            halfExtents = new Vector3(Mathf.Abs(scaledSize.x), Mathf.Abs(scaledSize.y), Mathf.Abs(scaledSize.z)) * 0.5f;
            return true;
        }

        private bool TryGetPreviewBounds(out Bounds bounds)
        {
            bounds = default;
            if (_preview == null) return false;

            bool initialized = false;
            foreach (var renderer in _preview.GetComponentsInChildren<Renderer>(true))
            {
                if (!initialized)
                {
                    bounds = renderer.bounds;
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return initialized;
        }

        private void SetPreviewColor(bool valid)
        {
            if (_preview == null) return;
            var visual = _preview.GetComponent<PlacementPreviewVisual>();
            visual?.SetValid(valid);
        }

        private void UpdateRotation()
        {
            if (rotateAction == null || _preview == null) return;

            Vector2 input = rotateAction.ReadValue<Vector2>();
            if (Mathf.Abs(input.x) < 0.1f) return;

            _rotationY = Mathf.Repeat(_rotationY + input.x * rotationSpeed * Time.deltaTime, 360f);
        }

        private void EnsureRotationAction()
        {
            if (rotateAction != null && rotateAction.bindings.Count > 0) return;

            rotateAction = new InputAction("RotateFurniture", InputActionType.Value);
            rotateAction.AddBinding("<XRController>{LeftHand}/thumbstick");
            rotateAction.AddBinding("<XRController>{RightHand}/thumbstick");
            rotateAction.AddCompositeBinding("2DVector")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
        }

        private void EnsureReleaseAction()
        {
            if (releaseAction != null && releaseAction.bindings.Count > 0) return;

            releaseAction = new InputAction("ReleaseFurnitureDrag", InputActionType.Button);
            releaseAction.AddBinding("<XRController>{LeftHand}/trigger");
            releaseAction.AddBinding("<XRController>{RightHand}/trigger");
            releaseAction.AddBinding("<Keyboard>/space");
        }

        private static void DisableInteractionForPreview(GameObject root)
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            foreach (var body in root.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.useGravity = false;
            }

            foreach (var behaviour in root.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour.GetType().Name == "XRGrabInteractable")
                {
                    behaviour.enabled = false;
                }
            }
        }
    }
}
