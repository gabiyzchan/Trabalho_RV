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
        public InputAction toggleEditModeAction;
        public InputAction deleteAction;
        public InputAction triggerAction;
        public InputAction rightTriggerAction;
        public InputAction rotateAction;
        public PlantaElementInspectorUI inspector;
        public float rotateSpeed = 90f;

        [Tooltip("Tempo (s) de gatilho apertado para começar a mover em vez de só selecionar.")]
        public float holdToMoveThreshold = 0.18f;
        public Color selectionColor = new Color(0.1f, 0.85f, 1f, 1f);

        private PlantaMaterialLibrary _materials;
        private PlantaEditableDocument _document;
        private PlantaElementHandle _selected;
        private FurnitureData _selectedFurniture;
        private PlacedStructure _selectedPlaced;
        private bool _editing;

        // Estado do gatilho/arraste
        private bool _triggerDown;
        private float _triggerDownTime;
        private bool _pressedOnHandle;
        private bool _moving;
        private bool _locomotionLocked;
        private Transform _moveTarget;
        private Vector3 _grabHitPoint;
        private Vector3 _moveStartPosition;
        private Quaternion _transformStartRotation;
        private bool _transformSession;
        private Vector3 _transformStartPosition;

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
            toggleEditModeAction.Enable();
            deleteAction.Enable();
            triggerAction.Enable();
            rightTriggerAction.Enable();
            rotateAction.Enable();
            toggleEditModeAction.performed += OnToggleEditMode;
        }

        private void OnDisable()
        {
            if (toggleEditModeAction != null) toggleEditModeAction.performed -= OnToggleEditMode;
            toggleEditModeAction?.Disable();
            deleteAction?.Disable();
            triggerAction?.Disable();
            rightTriggerAction?.Disable();
            rotateAction?.Disable();
            ExitEditMode();
        }

        private void OnToggleEditMode(InputAction.CallbackContext context)
        {
            if (_editing) ExitEditMode();
            else menu?.RequestEnterEditMode();
        }

        private void Update()
        {
            if (!_editing)
            {
                // Fora do modo Editar: apertar o gatilho direito sobre algo editável
                // entra automaticamente no modo e seleciona.
                TryAutoEnterEditMode();
                return;
            }

            if (_document == null || !_document.IsInitialized)
            {
                _document = FindFirstObjectByType<PlantaEditableDocument>();
            }

            UpdateTriggerInteraction();
            UpdateRotation();
            if (deleteAction != null && deleteAction.WasPressedThisFrame())
            {
                DeleteSelected();
            }
        }

        /// <summary>
        /// Detecta o gatilho direito apertado sobre uma estrutura/móvel editável e,
        /// se não houver nenhuma colocação em andamento, entra no modo Editar já
        /// selecionando o alvo e iniciando a mesma interação de gatilho.
        /// </summary>
        private void TryAutoEnterEditMode()
        {
            if (rightTriggerAction == null || placementRay == null) return;
            if (!rightTriggerAction.WasPressedThisFrame()) return;
            if (IsPlacementBusy()) return;
            if (!placementRay.TryGetHit(out RaycastHit hit)) return;
            if (!IsEditable(hit.collider)) return;

            EnterEditMode();
            // Trata o mesmo aperto de gatilho como a borda de descida da interação.
            _triggerDown = true;
            _triggerDownTime = Time.unscaledTime;
            HandleTriggerPress();
        }

        private bool IsPlacementBusy()
        {
            if (menu == null) return false;
            if (menu.furniturePlacement != null && menu.furniturePlacement.IsDragging) return true;
            if (menu.structurePlacement != null && menu.structurePlacement.IsPlacing) return true;
            if (menu.blueprintPlacement != null && menu.blueprintPlacement.IsPlacing) return true;
            return false;
        }

        private bool IsEditable(Collider collider)
        {
            if (collider == null) return false;
            if (collider.GetComponentInParent<PlacedStructure>() != null) return true;
            if (collider.GetComponentInParent<FurnitureData>() != null) return true;
            var doc = _document != null ? _document : FindFirstObjectByType<PlantaEditableDocument>();
            if (doc != null && doc.FindHandleForCollider(collider) != null) return true;
            return false;
        }

        public void EnterEditMode()
        {
            // O documento pode não existir (ex: só há estruturas avulsas e móveis).
            // O modo Editar continua funcionando para estes via marcadores próprios.
            _document = FindFirstObjectByType<PlantaEditableDocument>();
            _editing = true;
            menu?.ShowFeedback("Aponte para uma estrutura e dê um clique no gatilho para selecionar.");
        }

        public void ExitEditMode()
        {
            _editing = false;
            EndMove(false);
            _triggerDown = false;
            ClearSelection();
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

        /// <summary>
        /// Aplica uma textura/material do catálogo ao elemento selecionado e persiste
        /// o nome do material no data do elemento (WallData/FloorData/StairData).
        /// </summary>
        public void ApplySelectedTexture(TextureCatalogEntry entry)
        {
            if (entry == null) return;

            if (_selected == null && _selectedFurniture == null && _selectedPlaced == null)
            {
                menu?.ShowFeedback("Selecione uma estrutura ou móvel primeiro.");
                return;
            }

            PlantaMaterialLibrary library = ResolveMaterialLibrary();
            if (library == null)
            {
                menu?.ShowFeedback("Biblioteca de materiais não encontrada.");
                return;
            }

            Material baseMaterial = library.ResolveTexture(entry.materialName, entry.texture, entry.baseColor,
                entry.tilingPerMeter, entry.transparent);

            // Móvel selecionado: aplica a textura a todos os renderers do móvel.
            if (_selectedFurniture != null)
            {
                ApplyMaterialToRenderers(_selectedFurniture.GetComponentsInChildren<Renderer>(true), baseMaterial, entry);
                SetFurnitureHighlight(_selectedFurniture, true);
                menu?.ShowFeedback("Textura aplicada: " + entry.displayName);
                return;
            }

            // Estrutura avulsa (criada no Construir).
            if (_selectedPlaced != null)
            {
                ApplyMaterialToRenderers(_selectedPlaced.GetComponentsInChildren<Renderer>(true), baseMaterial, entry);
                _selectedPlaced.materialName = entry.materialName;
                SetRenderersHighlight(_selectedPlaced.GetComponentsInChildren<Renderer>(true), true);
                menu?.ShowFeedback("Textura aplicada: " + entry.displayName);
                return;
            }

            // Estrutura da planta.
            foreach (var visual in _selected.visualObjects)
            {
                if (visual == null) continue;
                ApplyMaterialToRenderers(visual.GetComponentsInChildren<Renderer>(true), baseMaterial, entry);
            }

            // Persiste o nome do material no data vivo para exportação/reconstrução.
            if (_selected.wallData != null) _selected.wallData.material = entry.materialName;
            if (_selected.floorData != null) _selected.floorData.material = entry.materialName;
            if (_selected.stairData != null) _selected.stairData.material = entry.materialName;

            // Reaplica o destaque de seleção por cima do material novo.
            SetHighlight(_selected, true);
            menu?.ShowFeedback("Textura aplicada: " + entry.displayName);
        }

        private static void ApplyMaterialToRenderers(Renderer[] renderers, Material baseMaterial, TextureCatalogEntry entry)
        {
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                if (entry.texture == null)
                {
                    renderer.sharedMaterial = baseMaterial;
                    continue;
                }

                // Instância por renderer para o tiling respeitar o tamanho de cada peça.
                var instance = new Material(baseMaterial);
                Vector3 size = renderer.bounds.size;
                float width = Mathf.Max(size.x, size.z);
                float height = Mathf.Max(0.01f, size.y);
                PlantaMaterialLibrary.ApplyTilingForSurface(instance, width, height, entry.tilingPerMeter);
                renderer.sharedMaterial = instance;
            }
        }

        private PlantaMaterialLibrary ResolveMaterialLibrary()
        {
            if (_materials != null) return _materials;
            if (_document != null) _materials = _document.GetComponentInParent<PlantaMaterialLibrary>();
            if (_materials == null) _materials = FindFirstObjectByType<PlantaMaterialLibrary>();
            return _materials;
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

        /// <summary>
        /// Clique curto do gatilho seleciona a estrutura na mira.
        /// Segurar o gatilho com uma estrutura selecionada a move junto com o ray.
        /// </summary>
        private void UpdateTriggerInteraction()
        {
            if (placementRay == null || triggerAction == null) return;

            bool pressed = triggerAction.IsPressed();

            // Borda de descida do gatilho
            if (pressed && !_triggerDown)
            {
                _triggerDown = true;
                _triggerDownTime = Time.unscaledTime;
                HandleTriggerPress();
            }
            // Gatilho mantido pressionado
            else if (pressed && _triggerDown)
            {
                if (!_moving && _pressedOnHandle && _selected != null &&
                    Time.unscaledTime - _triggerDownTime >= holdToMoveThreshold)
                {
                    BeginMove();
                }
                if (_moving) UpdateMove();
            }
            // Borda de subida do gatilho (soltou)
            else if (!pressed && _triggerDown)
            {
                _triggerDown = false;
                _pressedOnHandle = false;
                EndMove(true);
            }
        }

        private void HandleTriggerPress()
        {
            _pressedOnHandle = false;
            if (!placementRay.TryGetHit(out RaycastHit hit)) return;

            PlantaElementHandle handle = _document != null ? _document.FindHandleForCollider(hit.collider) : null;
            if (handle != null)
            {
                // Estrutura da planta: candidato a mover com o gatilho segurado.
                _pressedOnHandle = true;
                _grabHitPoint = hit.point;
                if (handle != _selected) SelectHandle(handle);
                return;
            }

            // Estrutura avulsa criada pela aba Construir: seleciona e permite mover.
            PlacedStructure placed = hit.collider.GetComponentInParent<PlacedStructure>();
            if (placed != null)
            {
                _pressedOnHandle = true;
                _grabHitPoint = hit.point;
                if (placed != _selectedPlaced) SelectPlaced(placed);
                return;
            }

            // Móvel: apenas seleciona (só permite trocar textura; move-se agarrando).
            FurnitureData furniture = hit.collider.GetComponentInParent<FurnitureData>();
            if (furniture != null && furniture != _selectedFurniture)
            {
                SelectFurniture(furniture);
            }
        }

        private void SelectHandle(PlantaElementHandle handle)
        {
            ClearSelection();
            _selected = handle;
            SetHighlight(_selected, true);
            inspector?.Bind(_selected);
            // Abre o painel de propriedades/texturas no lugar do catálogo.
            menu?.OpenEditInspectorPanel(true);
        }

        private void SelectFurniture(FurnitureData furniture)
        {
            ClearSelection();
            _selectedFurniture = furniture;
            SetFurnitureHighlight(furniture, true);
            // Painel só com texturas (móvel não tem dimensões editáveis aqui).
            inspector?.Bind(null);
            menu?.OpenEditInspectorPanel(false);
            menu?.ShowFeedback("Móvel selecionado: escolha uma textura.");
        }

        private void SelectPlaced(PlacedStructure placed)
        {
            ClearSelection();
            _selectedPlaced = placed;
            SetRenderersHighlight(placed.GetComponentsInChildren<Renderer>(true), true);
            // Estrutura avulsa: painel só com texturas (sem dimensões de planta).
            inspector?.Bind(null);
            menu?.OpenEditInspectorPanel(false);
            menu?.ShowFeedback("Estrutura selecionada: mova com o gatilho ou escolha uma textura.");
        }

        private void BeginMove()
        {
            _moveTarget = _selected != null ? _selected.transform
                : _selectedPlaced != null ? _selectedPlaced.transform : null;
            if (_moveTarget == null) return;

            _moving = true;
            _moveStartPosition = _moveTarget.position;

            _transformSession = true;
            _transformStartPosition = _moveTarget.position;
            _transformStartRotation = _moveTarget.rotation;

            if (!_locomotionLocked)
            {
                menu?.locomotionLock?.BeginLock();
                _locomotionLocked = true;
            }
        }

        private void UpdateMove()
        {
            if (_moveTarget == null) return;
            if (!placementRay.TryGetHit(out RaycastHit hit)) return;

            // Arrasta no plano horizontal seguindo o deslocamento do ponto do ray
            // desde o início do arraste, preservando a altura original da estrutura.
            Vector3 delta = hit.point - _grabHitPoint;
            delta.y = 0f;
            Vector3 target = _moveStartPosition + delta;
            target.y = _moveTarget.position.y;
            _moveTarget.position = target;
            Physics.SyncTransforms();
        }

        private void EndMove(bool commitHistory)
        {
            if (_moving)
            {
                _moving = false;
                if (commitHistory) FinishTransformSession();
                else _transformSession = false;
            }

            if (_locomotionLocked)
            {
                menu?.locomotionLock?.EndLock();
                _locomotionLocked = false;
            }
        }

        private void UpdateRotation()
        {
            Transform target = ActiveTransform();
            if (target == null || rotateAction == null) return;

            // Gira usando o eixo horizontal do joystick esquerdo (rotação em torno de Y).
            Vector2 rotate = rotateAction.ReadValue<Vector2>();
            bool rotating = Mathf.Abs(rotate.x) >= 0.15f;

            if (rotating)
            {
                if (!_transformSession)
                {
                    _transformSession = true;
                    _transformStartPosition = target.position;
                    _transformStartRotation = target.rotation;
                }

                target.Rotate(Vector3.up, rotate.x * rotateSpeed * Time.deltaTime, Space.World);
                Physics.SyncTransforms();
            }
            else if (_transformSession && !_moving)
            {
                // Joystick voltou ao centro e não há arraste em curso: fecha a sessão.
                FinishTransformSession();
            }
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
            Transform target = ActiveTransform();
            if (target != null)
            {
                _history.PushTransform(target, _transformStartPosition, _transformStartRotation);
            }
        }

        private Transform ActiveTransform()
        {
            if (_selected != null) return _selected.transform;
            if (_selectedPlaced != null) return _selectedPlaced.transform;
            return null;
        }

        private void ClearSelection()
        {
            FinishTransformSession();
            SetHighlight(_selected, false);
            SetFurnitureHighlight(_selectedFurniture, false);
            if (_selectedPlaced != null) SetRenderersHighlight(_selectedPlaced.GetComponentsInChildren<Renderer>(true), false);
            _selected = null;
            _selectedFurniture = null;
            _selectedPlaced = null;
            _moveTarget = null;
            inspector?.Bind(null);
        }

        private void SetFurnitureHighlight(FurnitureData furniture, bool active)
        {
            if (furniture == null) return;
            SetRenderersHighlight(furniture.GetComponentsInChildren<Renderer>(true), active);
        }

        private void SetRenderersHighlight(Renderer[] renderers, bool active)
        {
            if (renderers == null) return;
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;
                if (!active)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                Color tint = Color.Lerp(Color.white, selectionColor, 0.35f);
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor("_Color", tint);
                block.SetColor("_BaseColor", tint);
                renderer.SetPropertyBlock(block);
            }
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

                    // Tint suave (multiplica a textura em vez de substituí-la), para que
                    // a textura aplicada (ex: azulejo) continue visível quando selecionada.
                    Color tint = Color.Lerp(Color.white, selectionColor, 0.35f);
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    block.SetColor("_Color", tint);
                    block.SetColor("_BaseColor", tint);
                    renderer.SetPropertyBlock(block);
                }
            }
        }

        private void EnsureAction()
        {
            if (toggleEditModeAction != null && toggleEditModeAction.bindings.Count > 0) return;

            // Botão A do controle direito liga/desliga o modo Editar.
            toggleEditModeAction = new InputAction("ToggleEditMode", InputActionType.Button);
            toggleEditModeAction.AddBinding("<XRController>{RightHand}/primaryButton");
            toggleEditModeAction.AddBinding("<Keyboard>/e");

            deleteAction = new InputAction("DeletePlantaElement", InputActionType.Button);
            deleteAction.AddBinding("<XRController>{LeftHand}/grip");
            deleteAction.AddBinding("<XRController>{RightHand}/grip");
            deleteAction.AddBinding("<Keyboard>/delete");

            // Gatilho: clique curto seleciona; segurar move.
            triggerAction = new InputAction("EditTrigger", InputActionType.Button);
            triggerAction.AddBinding("<XRController>{LeftHand}/trigger");
            triggerAction.AddBinding("<XRController>{RightHand}/trigger");
            triggerAction.AddBinding("<Keyboard>/enter");

            // Gatilho direito: entra no modo Editar ao apontar para algo editável.
            rightTriggerAction = new InputAction("EnterEditTrigger", InputActionType.Button);
            rightTriggerAction.AddBinding("<XRController>{RightHand}/trigger");
            rightTriggerAction.AddBinding("<Keyboard>/enter");

            // Joystick esquerdo: eixo horizontal (X) gira em torno de Y.
            rotateAction = new InputAction("RotatePlantaElement", InputActionType.Value);
            rotateAction.AddBinding("<XRController>{LeftHand}/thumbstick");
            rotateAction.AddCompositeBinding("2DVector")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
        }
    }
}
