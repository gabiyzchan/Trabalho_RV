using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Catalog
{
    /// <summary>
    /// Controlador do menu VR. Pode usar referências de um prefab de UI existente
    /// ou criar uma interface funcional automaticamente em runtime.
    /// </summary>
    [RequireComponent(typeof(CatalogMenuInput))]
    public class CatalogMenuController : MonoBehaviour
    {
        public static CatalogMenuController Instance { get; private set; }

        [Header("Catálogo")]
        public CatalogDefinition catalog;
        public TextureCatalog textureCatalog;
        public bool autoCreateInterface = true;

        [Header("Âncora do Canvas automático")]
        public Transform cameraTransform;
        public Vector3 menuLocalPosition = new Vector3(-0.25f, -0.05f, 0.9f);
        public float worldScale = 0.0015f;

        [Header("Referências opcionais da UI")]
        public GameObject menuRoot;
        public GameObject toggleButtonObject;
        public GameObject furniturePanel;
        public GameObject blueprintsPanel;
        public GameObject structuresPanel;
        public GameObject editPanel;
        public GameObject detailsPanel;
        public TMP_Text detailsTitleText;
        public TMP_Text detailsBrandText;
        public TMP_Text detailsDimensionsText;
        public TMP_Text detailsPriceText;
        public TMP_Text detailsDescriptionText;
        public Button detailsBackButton;
        public Transform furnitureContent;
        public Transform blueprintsContent;
        public Transform structuresContent;
        public Transform texturesContent;
        public GameObject texturesSection;
        public TMP_Text texturesHintText;
        public Button closeButton;
        public Button catalogModeButton;
        public Button createModeButton;
        public Button furnitureTabButton;
        public Button blueprintsTabButton;
        public Button structuresTabButton;
        public Button editTabButton;
        public Button undoButton;
        public Button redoButton;
        public TMP_InputField structureLengthInput;
        public TMP_InputField structureWidthInput;
        public TMP_InputField structureHeightInput;
        public Button confirmButton;
        public Button cancelButton;
        public TMP_Text feedbackText;

        [Header("Controladores")]
        public FurniturePlacementController furniturePlacement;
        public BlueprintPlacementController blueprintPlacement;
        public PlantaElementPlacementController structurePlacement;
        public PlantaElementEditorController elementEditor;
        public PlantaElementInspectorUI elementInspector;
        public XRLocomotionLock locomotionLock;
        public BlueprintRuntimeController blueprintRuntime;
        public CatalogPlacementRay placementRay;

        [Header("Feedback")]
        public float feedbackDuration = 2.5f;

        private bool _menuOpen;
        private bool _menuHiddenForPlacement;
        private float _feedbackVisibleUntil;
        private TMP_Text _feedbackText;
        private Sprite _roundedSprite;

        private enum MenuMode { Catalog, Create }
        private MenuMode _mode = MenuMode.Catalog;

        public bool IsOpen => _menuOpen;

        private void Awake()
        {
            Instance = this;
            EnsureEventSystem();
            EnsureControllers();

            if (autoCreateInterface && menuRoot == null)
            {
                BuildRuntimeInterface();
            }

            WireUiEvents();
            PopulateCatalog();
            SetPlacementControlsVisible(false);
            SetMenuVisible(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                bool wasPlacing = _menuHiddenForPlacement ||
                                  (furniturePlacement != null && furniturePlacement.IsDragging) ||
                                  (blueprintPlacement != null && blueprintPlacement.IsPlacing) ||
                                  (structurePlacement != null && structurePlacement.IsPlacing);
                if (wasPlacing)
                {
                    furniturePlacement?.CancelDrag();
                    blueprintPlacement?.CancelPlacement(false);
                    structurePlacement?.CancelPlacement();
                    RestoreMenuAfterPlacement();
                    ShowFeedback("Colocação cancelada.");
                }
            }

            if (_feedbackText != null && _feedbackText.gameObject.activeSelf && Time.time > _feedbackVisibleUntil)
            {
                _feedbackText.gameObject.SetActive(false);
            }
        }

        public void ToggleMenu()
        {
            if (_menuOpen) CloseMenu();
            else OpenMenu();
        }

        public void OpenMenu()
        {
            _menuOpen = true;
            SetMenuVisible(true);
        }

        public void CloseMenu()
        {
            bool wasSuspended = _menuHiddenForPlacement;
            _menuHiddenForPlacement = false;
            if (wasSuspended) locomotionLock?.EndLock();
            furniturePlacement?.CancelDrag();
            blueprintPlacement?.CancelPlacement(false);
            structurePlacement?.CancelPlacement();
            elementEditor?.ExitEditMode();
            _menuOpen = false;
            SetMenuVisible(false);
        }

        /// <summary>
        /// Modo Catálogo: contém as sub-abas Móveis e Plantas.
        /// </summary>
        public void EnterCatalogMode()
        {
            _mode = MenuMode.Catalog;
            elementEditor?.ExitEditMode();
            SelectFurnitureTab();
        }

        /// <summary>
        /// Modo Criar: contém as sub-abas Construir e Editar.
        /// </summary>
        public void EnterCreateMode()
        {
            _mode = MenuMode.Create;
            SelectStructuresTab();
        }

        private void UpdateModeAndSubtabs()
        {
            // Mostra apenas as sub-abas do modo atual.
            bool catalog = _mode == MenuMode.Catalog;
            if (furnitureTabButton != null) furnitureTabButton.gameObject.SetActive(catalog);
            if (blueprintsTabButton != null) blueprintsTabButton.gameObject.SetActive(catalog);
            if (structuresTabButton != null) structuresTabButton.gameObject.SetActive(!catalog);
            if (editTabButton != null) editTabButton.gameObject.SetActive(!catalog);

            SetTabColor(catalogModeButton, catalog);
            SetTabColor(createModeButton, !catalog);
        }

        public void SelectFurnitureTab()
        {
            _mode = MenuMode.Catalog;
            if (furniturePanel != null) furniturePanel.SetActive(true);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(false);
            if (structuresPanel != null) structuresPanel.SetActive(false);
            if (editPanel != null) editPanel.SetActive(false);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            UpdateTabVisuals();
        }

        public void SelectBlueprintsTab()
        {
            _mode = MenuMode.Catalog;
            if (furniturePanel != null) furniturePanel.SetActive(false);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(true);
            if (structuresPanel != null) structuresPanel.SetActive(false);
            if (editPanel != null) editPanel.SetActive(false);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            UpdateTabVisuals();
        }

        public void SelectStructuresTab()
        {
            _mode = MenuMode.Create;
            elementEditor?.ExitEditMode();
            if (furniturePanel != null) furniturePanel.SetActive(false);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(false);
            if (structuresPanel != null) structuresPanel.SetActive(true);
            if (editPanel != null) editPanel.SetActive(false);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            UpdateTabVisuals();
        }

        public void SelectEditTab()
        {
            _mode = MenuMode.Create;
            if (furniturePanel != null) furniturePanel.SetActive(false);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(false);
            if (structuresPanel != null) structuresPanel.SetActive(false);
            if (editPanel != null) editPanel.SetActive(true);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            UpdateTabVisuals();
            UpdateTexturePalette(elementEditor != null && elementEditor.Selected != null);
            elementEditor?.EnterEditMode();
        }

        /// <summary>
        /// Entra no modo Editar a partir do botão A do controle (fora da UI).
        /// Abre o menu já na aba Editar.
        /// </summary>
        public void RequestEnterEditMode()
        {
            OpenMenu();
            SelectEditTab();
        }

        /// <summary>
        /// Mostra o painel de propriedades/texturas no lugar do catálogo quando uma
        /// estrutura ou móvel é selecionado. Se o menu estiver fechado, abre-o nessa tela.
        /// showDimensions = false esconde os campos de dimensão (caso de móveis, que
        /// só permitem trocar textura).
        /// </summary>
        public void OpenEditInspectorPanel(bool showDimensions)
        {
            if (!_menuOpen) OpenMenu();
            _mode = MenuMode.Create;
            if (furniturePanel != null) furniturePanel.SetActive(false);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(false);
            if (structuresPanel != null) structuresPanel.SetActive(false);
            if (editPanel != null) editPanel.SetActive(true);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            if (elementInspector != null) elementInspector.SetDimensionsVisible(showDimensions);
            UpdateTabVisuals();
            UpdateTexturePalette(true);
        }

        /// <summary>
        /// Abre o catálogo diretamente na tela de informações do móvel selecionado.
        /// </summary>
        public void ShowFurnitureDetails(FurnitureData data)
        {
            if (data == null) return;

            OpenMenu();
            if (furniturePanel != null) furniturePanel.SetActive(false);
            if (blueprintsPanel != null) blueprintsPanel.SetActive(false);
            if (structuresPanel != null) structuresPanel.SetActive(false);
            if (editPanel != null) editPanel.SetActive(false);
            if (detailsPanel != null) detailsPanel.SetActive(true);

            if (detailsTitleText != null) detailsTitleText.text = data.furnitureName;
            if (detailsBrandText != null) detailsBrandText.text = string.IsNullOrWhiteSpace(data.brand) ? "Marca: Não informada" : $"Marca: {data.brand}";
            if (detailsDimensionsText != null) detailsDimensionsText.text = $"Dimensões: {data.dimensions}";
            if (detailsPriceText != null) detailsPriceText.text = string.IsNullOrWhiteSpace(data.price) ? "Valor: A definir" : $"Valor: {data.price}";
            if (detailsDescriptionText != null) detailsDescriptionText.text = data.description;
            UpdateTabVisuals();
        }

        private void UpdateTabVisuals()
        {
            UpdateModeAndSubtabs();
            SetTabColor(furnitureTabButton, furniturePanel != null && furniturePanel.activeSelf);
            SetTabColor(blueprintsTabButton, blueprintsPanel != null && blueprintsPanel.activeSelf);
            SetTabColor(structuresTabButton, structuresPanel != null && structuresPanel.activeSelf);
            SetTabColor(editTabButton, editPanel != null && editPanel.activeSelf);
        }

        private static void SetTabColor(Button button, bool active)
        {
            if (button == null || button.targetGraphic == null) return;
            button.targetGraphic.color = active
                ? new Color(0.28f, 0.52f, 0.72f, 1f)
                : new Color(0.18f, 0.28f, 0.4f, 1f);
        }

        public void BeginFurnitureDrag(FurnitureCatalogEntry entry)
        {
            if (!_menuOpen) OpenMenu();
            furniturePlacement?.BeginDrag(entry);
            if (furniturePlacement != null && furniturePlacement.IsDragging)
            {
                SuspendMenuForPlacement();
            }
        }

        public void EndFurnitureDrag()
        {
            furniturePlacement?.EndDrag();
        }

        public void CancelFurnitureDrag()
        {
            furniturePlacement?.CancelDrag();
        }

        public void BeginBlueprintPlacement(BlueprintCatalogEntry entry)
        {
            if (!_menuOpen) OpenMenu();
            blueprintPlacement?.BeginPlacement(entry);
            if (blueprintPlacement != null && blueprintPlacement.IsPlacing)
            {
                SuspendMenuForPlacement();
            }
        }

        public void EndBlueprintPlacement()
        {
            blueprintPlacement?.EndPlacement();
        }

        public void BeginStructureDrag(StructureCatalogEntry entry)
        {
            if (!_menuOpen) OpenMenu();
            float length = ReadStructureValue(structureLengthInput, entry != null ? entry.defaultLength : 2f);
            float width = ReadStructureValue(structureWidthInput, entry != null ? entry.defaultWidth : 0.15f);
            float height = ReadStructureValue(structureHeightInput, entry != null ? entry.defaultHeight : 2.8f);
            structurePlacement?.BeginPlacement(entry, length, width, height);
            if (structurePlacement != null && structurePlacement.IsPlacing) SuspendMenuForPlacement();
        }

        public void EndStructureDrag()
        {
            structurePlacement?.EndPlacement();
        }

        public void ConfirmBlueprintPlacement()
        {
            blueprintPlacement?.ConfirmPlacement();
        }

        public void CancelBlueprintPlacement()
        {
            blueprintPlacement?.CancelPlacement(true);
        }

        public void UndoEdit()
        {
            elementEditor?.Undo();
        }

        public void RedoEdit()
        {
            elementEditor?.Redo();
        }

        public void SuspendMenuForPlacement()
        {
            if (!_menuHiddenForPlacement) locomotionLock?.BeginLock();
            _menuHiddenForPlacement = true;
            _menuOpen = false;
            SetMenuVisible(false);
        }

        public void RestoreMenuAfterPlacement()
        {
            if (!_menuHiddenForPlacement) return;
            _menuHiddenForPlacement = false;
            locomotionLock?.EndLock();
            OpenMenu();
        }

        public void SetPlacementControlsVisible(bool visible)
        {
            if (confirmButton != null) confirmButton.gameObject.SetActive(visible);
            if (cancelButton != null) cancelButton.gameObject.SetActive(visible);
        }

        public void ShowFeedback(string message)
        {
            if (_feedbackText == null) _feedbackText = feedbackText;
            if (_feedbackText == null) return;

            _feedbackText.text = message;
            _feedbackText.gameObject.SetActive(true);
            _feedbackVisibleUntil = Time.time + feedbackDuration;
        }

        private void EnsureControllers()
        {
            if (placementRay == null) placementRay = GetComponent<CatalogPlacementRay>();
            if (placementRay == null) placementRay = gameObject.AddComponent<CatalogPlacementRay>();

            if (furniturePlacement == null) furniturePlacement = GetComponent<FurniturePlacementController>();
            if (furniturePlacement == null) furniturePlacement = gameObject.AddComponent<FurniturePlacementController>();
            furniturePlacement.menu = this;
            furniturePlacement.placementRay = placementRay;

            if (blueprintPlacement == null) blueprintPlacement = GetComponent<BlueprintPlacementController>();
            if (blueprintPlacement == null) blueprintPlacement = gameObject.AddComponent<BlueprintPlacementController>();
            blueprintPlacement.menu = this;
            blueprintPlacement.placementRay = placementRay;

            if (structurePlacement == null) structurePlacement = GetComponent<PlantaElementPlacementController>();
            if (structurePlacement == null) structurePlacement = gameObject.AddComponent<PlantaElementPlacementController>();
            structurePlacement.menu = this;
            structurePlacement.placementRay = placementRay;

            if (elementEditor == null) elementEditor = GetComponent<PlantaElementEditorController>();
            if (elementEditor == null) elementEditor = gameObject.AddComponent<PlantaElementEditorController>();
            elementEditor.menu = this;
            elementEditor.placementRay = placementRay;
            if (elementInspector != null) elementEditor.inspector = elementInspector;

            if (locomotionLock == null) locomotionLock = GetComponent<XRLocomotionLock>();
            if (locomotionLock == null) locomotionLock = gameObject.AddComponent<XRLocomotionLock>();

            if (blueprintRuntime == null) blueprintRuntime = GetComponent<BlueprintRuntimeController>();
            if (blueprintRuntime == null) blueprintRuntime = gameObject.AddComponent<BlueprintRuntimeController>();
            blueprintPlacement.runtimeController = blueprintRuntime;
        }

        private void WireUiEvents()
        {
            if (closeButton != null) closeButton.onClick.AddListener(CloseMenu);
            if (catalogModeButton != null) catalogModeButton.onClick.AddListener(EnterCatalogMode);
            if (createModeButton != null) createModeButton.onClick.AddListener(EnterCreateMode);
            if (furnitureTabButton != null) furnitureTabButton.onClick.AddListener(SelectFurnitureTab);
            if (blueprintsTabButton != null) blueprintsTabButton.onClick.AddListener(SelectBlueprintsTab);
            if (structuresTabButton != null) structuresTabButton.onClick.AddListener(SelectStructuresTab);
            if (editTabButton != null) editTabButton.onClick.AddListener(SelectEditTab);
            if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmBlueprintPlacement);
            if (cancelButton != null) cancelButton.onClick.AddListener(CancelBlueprintPlacement);
            if (elementInspector != null && elementInspector.applyButton != null) elementInspector.applyButton.onClick.AddListener(elementInspector.Apply);
            if (undoButton != null) undoButton.onClick.AddListener(UndoEdit);
            if (redoButton != null) redoButton.onClick.AddListener(RedoEdit);

            if (_feedbackText == null) _feedbackText = feedbackText;
            SelectFurnitureTab();
        }

        private void PopulateCatalog()
        {
            ClearContent(furnitureContent);
            ClearContent(blueprintsContent);
            ClearContent(structuresContent);

            if (catalog == null)
            {
                ShowFeedback("Nenhum catálogo foi configurado.");
                return;
            }

            if (catalog.furniture != null)
            {
                foreach (var entry in catalog.furniture)
                {
                    if (entry == null) continue;
                    CreateFurnitureCard(entry);
                }
            }

            if (catalog.blueprints != null)
            {
                foreach (var entry in catalog.blueprints)
                {
                    if (entry == null) continue;
                    CreateBlueprintCard(entry);
                }
            }

            if (catalog.structures != null)
            {
                foreach (var entry in catalog.structures)
                {
                    if (entry == null) continue;
                    CreateStructureCard(entry);
                }
            }
        }

        private void CreateFurnitureCard(FurnitureCatalogEntry entry)
        {
            if (furnitureContent == null) return;

            GameObject card = CreateCardRoot("Furniture_" + SafeName(entry.displayName), furnitureContent);
            FurnitureCatalogItem item = card.AddComponent<FurnitureCatalogItem>();
            item.previewImage = CreateCardImage(card.transform, entry.previewSprite);
            item.titleText = CreateCardText(card.transform, entry.displayName);
            item.Bind(entry, this);

            // Botão "i" no canto superior direito do card para ver a ficha técnica direto do catálogo
            GameObject infoBtnGo = CreateButton(card.transform, "InfoButton", "i", new Vector2(36f, 36f));
            SetAnchors(infoBtnGo.GetComponent<RectTransform>(), new Vector2(0.76f, 0.72f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
            Image infoImg = infoBtnGo.GetComponent<Image>();
            if (infoImg != null) infoImg.color = new Color(0.18f, 0.52f, 0.85f, 0.95f);

            Button infoBtn = infoBtnGo.GetComponent<Button>();
            infoBtn.onClick.AddListener(() =>
            {
                FurnitureData data = entry.furniturePrefab != null ? entry.furniturePrefab.GetComponent<FurnitureData>() : null;
                if (data != null)
                {
                    ShowFurnitureDetails(data);
                }
                else
                {
                    ShowFeedback("Este item ainda não possui ficha técnica.");
                }
            });
        }

        private void CreateBlueprintCard(BlueprintCatalogEntry entry)
        {
            if (blueprintsContent == null) return;

            GameObject card = CreateCardRoot("Blueprint_" + SafeName(entry.displayName), blueprintsContent);
            BlueprintCatalogItem item = card.AddComponent<BlueprintCatalogItem>();
            item.previewImage = CreateCardImage(card.transform, entry.previewSprite);
            item.titleText = CreateCardText(card.transform, entry.displayName);
            item.Bind(entry, this);
        }

        private void CreateStructureCard(StructureCatalogEntry entry)
        {
            if (structuresContent == null) return;
            GameObject card = CreateCardRoot("Structure_" + SafeName(entry.displayName), structuresContent);
            StructureCatalogItem item = card.AddComponent<StructureCatalogItem>();
            item.previewImage = CreateCardImage(card.transform, entry.previewSprite);
            item.titleText = CreateCardText(card.transform, entry.displayName);
            item.Bind(entry, this);
        }

        /// <summary>
        /// Mostra a paleta de texturas quando há um elemento selecionado na aba Editar
        /// e esconde quando não há. A lista é populada uma única vez.
        /// </summary>
        public void UpdateTexturePalette(bool hasSelection)
        {
            if (texturesSection == null) return;

            if (hasSelection && texturesContent != null && texturesContent.childCount == 0)
            {
                PopulateTextures();
            }

            if (texturesHintText != null)
            {
                texturesHintText.gameObject.SetActive(!hasSelection);
            }
            if (texturesContent != null)
            {
                texturesContent.gameObject.SetActive(hasSelection);
            }
        }

        private void PopulateTextures()
        {
            ClearContent(texturesContent);
            if (textureCatalog == null || textureCatalog.textures == null) return;

            foreach (var entry in textureCatalog.textures)
            {
                if (entry == null) continue;
                CreateTextureCard(entry);
            }
        }

        private void CreateTextureCard(TextureCatalogEntry entry)
        {
            if (texturesContent == null) return;
            GameObject card = CreateCardRoot("Texture_" + SafeName(entry.displayName), texturesContent);
            TextureCatalogItem item = card.AddComponent<TextureCatalogItem>();
            item.previewImage = CreateCardImage(card.transform, entry.previewSprite);
            item.titleText = CreateCardText(card.transform, entry.displayName);
            item.Bind(entry, this);
        }

        public void ApplyTextureToSelection(TextureCatalogEntry entry)
        {
            elementEditor?.ApplySelectedTexture(entry);
        }

        private void BuildRuntimeInterface()
        {
            Camera camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : Camera.main;
            Transform cameraParent = cameraTransform != null ? cameraTransform : camera != null ? camera.transform : null;

            GameObject canvasObject = new GameObject("CatalogCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(cameraParent, false);
            // Versões anteriores usavam x negativo demais e deixavam o painel fora do campo de visão.
            // Corrige automaticamente o valor antigo serializado no objeto da cena.
            Vector3 visiblePosition = menuLocalPosition;
            if (visiblePosition.x > -0.18f || visiblePosition.x < -0.35f)
            {
                visiblePosition = new Vector3(-0.25f, -0.05f, 0.9f);
                menuLocalPosition = visiblePosition;
            }
            canvasObject.transform.localPosition = visiblePosition;
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * worldScale;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1000f, 700f);

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 20f;
            AddComponentByType(canvasObject, "UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster");
            _roundedSprite = CreateRoundedSprite();

            toggleButtonObject = CreateButton(canvasObject.transform, "OpenCatalog", "CATÁLOGO", new Vector2(125f, 60f));
            SetAnchors(toggleButtonObject.GetComponent<RectTransform>(), new Vector2(0.03f, 0.055f), new Vector2(0.03f, 0.055f), new Vector2(125f, 60f), Vector2.zero);
            toggleButtonObject.GetComponent<Button>().onClick.AddListener(ToggleMenu);

            menuRoot = CreatePanel(canvasObject.transform, "CatalogWindow", new Color(0.04f, 0.055f, 0.08f, 0.96f));
            SetAnchors(menuRoot.GetComponent<RectTransform>(), new Vector2(0.02f, 0.08f), new Vector2(0.58f, 0.94f), Vector2.zero, Vector2.zero);

            GameObject header = CreateUiObject("Header", menuRoot.transform);
            SetAnchors(header.GetComponent<RectTransform>(), new Vector2(0f, 0.89f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            CreateText(header.transform, "Catálogo", 30, TextAlignmentOptions.Left, new Vector2(0.05f, 0.2f), new Vector2(0.7f, 0.8f));
            closeButton = CreateButton(header.transform, "Close", "X", new Vector2(60f, 60f)).GetComponent<Button>();
            SetAnchors(closeButton.GetComponent<RectTransform>(), new Vector2(0.88f, 0.15f), new Vector2(0.98f, 0.85f), Vector2.zero, Vector2.zero);

            // Barra de modos: CATÁLOGO (Móveis/Plantas) e CRIAR (Construir/Editar).
            GameObject modes = CreateUiObject("Modes", menuRoot.transform);
            SetAnchors(modes.GetComponent<RectTransform>(), new Vector2(0f, 0.815f), new Vector2(1f, 0.885f), Vector2.zero, Vector2.zero);
            catalogModeButton = CreateButton(modes.transform, "CatalogMode", "CATÁLOGO", new Vector2(220f, 52f)).GetComponent<Button>();
            createModeButton = CreateButton(modes.transform, "CreateMode", "CRIAR", new Vector2(220f, 52f)).GetComponent<Button>();
            SetAnchors(catalogModeButton.GetComponent<RectTransform>(), new Vector2(0.03f, 0.1f), new Vector2(0.49f, 0.9f), Vector2.zero, Vector2.zero);
            SetAnchors(createModeButton.GetComponent<RectTransform>(), new Vector2(0.51f, 0.1f), new Vector2(0.97f, 0.9f), Vector2.zero, Vector2.zero);

            // Sub-abas (mudam conforme o modo).
            GameObject tabs = CreateUiObject("Tabs", menuRoot.transform);
            SetAnchors(tabs.GetComponent<RectTransform>(), new Vector2(0f, 0.74f), new Vector2(1f, 0.805f), Vector2.zero, Vector2.zero);
            furnitureTabButton = CreateButton(tabs.transform, "FurnitureTab", "MÓVEIS", new Vector2(130f, 50f)).GetComponent<Button>();
            blueprintsTabButton = CreateButton(tabs.transform, "BlueprintsTab", "PLANTAS", new Vector2(130f, 50f)).GetComponent<Button>();
            structuresTabButton = CreateButton(tabs.transform, "StructuresTab", "CONSTRUIR", new Vector2(130f, 50f)).GetComponent<Button>();
            editTabButton = CreateButton(tabs.transform, "EditTab", "EDITAR", new Vector2(130f, 50f)).GetComponent<Button>();
            // Móveis/Plantas e Construir/Editar ocupam o mesmo par de posições;
            // apenas um par fica visível por vez conforme o modo.
            SetAnchors(furnitureTabButton.GetComponent<RectTransform>(), new Vector2(0.03f, 0.1f), new Vector2(0.49f, 0.9f), Vector2.zero, Vector2.zero);
            SetAnchors(blueprintsTabButton.GetComponent<RectTransform>(), new Vector2(0.51f, 0.1f), new Vector2(0.97f, 0.9f), Vector2.zero, Vector2.zero);
            SetAnchors(structuresTabButton.GetComponent<RectTransform>(), new Vector2(0.03f, 0.1f), new Vector2(0.49f, 0.9f), Vector2.zero, Vector2.zero);
            SetAnchors(editTabButton.GetComponent<RectTransform>(), new Vector2(0.51f, 0.1f), new Vector2(0.97f, 0.9f), Vector2.zero, Vector2.zero);

            furniturePanel = CreatePanel(menuRoot.transform, "FurniturePanel", new Color(0.08f, 0.1f, 0.14f, 0.8f));
            blueprintsPanel = CreatePanel(menuRoot.transform, "BlueprintsPanel", new Color(0.08f, 0.1f, 0.14f, 0.8f));
            structuresPanel = CreatePanel(menuRoot.transform, "StructuresPanel", new Color(0.08f, 0.1f, 0.14f, 0.8f));
            editPanel = CreatePanel(menuRoot.transform, "EditPanel", new Color(0.08f, 0.1f, 0.14f, 0.8f));
            detailsPanel = CreatePanel(menuRoot.transform, "DetailsPanel", new Color(0.08f, 0.1f, 0.14f, 0.9f));
            SetAnchors(furniturePanel.GetComponent<RectTransform>(), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.73f), Vector2.zero, Vector2.zero);
            SetAnchors(blueprintsPanel.GetComponent<RectTransform>(), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.73f), Vector2.zero, Vector2.zero);
            SetAnchors(structuresPanel.GetComponent<RectTransform>(), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.73f), Vector2.zero, Vector2.zero);
            SetAnchors(editPanel.GetComponent<RectTransform>(), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.73f), Vector2.zero, Vector2.zero);
            SetAnchors(detailsPanel.GetComponent<RectTransform>(), new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.73f), Vector2.zero, Vector2.zero);

            detailsTitleText = CreateText(detailsPanel.transform, "Nome do Móvel", 28, TextAlignmentOptions.Left, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.95f));
            detailsBrandText = CreateText(detailsPanel.transform, "Marca: -", 22, TextAlignmentOptions.Left, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.78f));
            detailsDimensionsText = CreateText(detailsPanel.transform, "Dimensões: -", 22, TextAlignmentOptions.Left, new Vector2(0.05f, 0.53f), new Vector2(0.95f, 0.65f));
            detailsPriceText = CreateText(detailsPanel.transform, "Valor: -", 24, TextAlignmentOptions.Left, new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.52f));
            detailsDescriptionText = CreateText(detailsPanel.transform, "Descrição do móvel.", 20, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.39f));
            detailsBackButton = CreateButton(detailsPanel.transform, "DetailsBack", "← Voltar ao Catálogo", new Vector2(260f, 50f)).GetComponent<Button>();
            SetAnchors(detailsBackButton.GetComponent<RectTransform>(), new Vector2(0.05f, 0.04f), new Vector2(0.55f, 0.15f), Vector2.zero, Vector2.zero);
            detailsBackButton.onClick.AddListener(SelectFurnitureTab);
            detailsPanel.SetActive(false);

            furnitureContent = CreateContent(furniturePanel.transform, "FurnitureContent");
            blueprintsContent = CreateContent(blueprintsPanel.transform, "BlueprintsContent");
            structuresContent = CreateContent(structuresPanel.transform, "StructuresContent");
            structureLengthInput = CreateInputField(structuresPanel.transform, "Length", "Comprimento", new Vector2(0.04f, 0.84f), new Vector2(0.31f, 0.97f));
            structureWidthInput = CreateInputField(structuresPanel.transform, "Width", "Largura", new Vector2(0.35f, 0.84f), new Vector2(0.62f, 0.97f));
            structureHeightInput = CreateInputField(structuresPanel.transform, "Height", "Altura", new Vector2(0.66f, 0.84f), new Vector2(0.96f, 0.97f));
            TMP_Text editTitle = CreateText(editPanel.transform, "Nenhum elemento selecionado", 22, TextAlignmentOptions.Center, new Vector2(0.06f, 0.92f), new Vector2(0.94f, 0.99f));
            var inspector = editPanel.AddComponent<PlantaElementInspectorUI>();
            inspector.titleText = editTitle;
            inspector.heightInput = CreateInputField(editPanel.transform, "EditHeight", "Altura", new Vector2(0.06f, 0.80f), new Vector2(0.37f, 0.90f));
            inspector.thicknessInput = CreateInputField(editPanel.transform, "EditThickness", "Espessura", new Vector2(0.39f, 0.80f), new Vector2(0.69f, 0.90f));
            inspector.elevationInput = CreateInputField(editPanel.transform, "EditElevation", "Elevação", new Vector2(0.71f, 0.80f), new Vector2(0.94f, 0.90f));
            inspector.applyButton = CreateButton(editPanel.transform, "ApplyElement", "APLICAR DIMENSÕES", new Vector2(220f, 44f)).GetComponent<Button>();
            SetAnchors(inspector.applyButton.GetComponent<RectTransform>(), new Vector2(0.30f, 0.70f), new Vector2(0.70f, 0.785f), Vector2.zero, Vector2.zero);
            inspector.editor = elementEditor;
            inspector.menu = this;
            elementInspector = inspector;

            // Paleta de texturas: visível apenas com um elemento selecionado.
            CreateText(editPanel.transform, "Texturas", 20, TextAlignmentOptions.Left, new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.69f));
            texturesHintText = CreateText(editPanel.transform, "Selecione uma estrutura para ver as texturas.", 18, TextAlignmentOptions.Center, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.62f));
            texturesSection = CreateUiObject("TexturesSection", editPanel.transform);
            SetAnchors(texturesSection.GetComponent<RectTransform>(), new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.62f), Vector2.zero, Vector2.zero);
            texturesContent = CreateContent(texturesSection.transform, "TexturesContent");
            texturesContent.gameObject.SetActive(false);

            undoButton = CreateButton(editPanel.transform, "UndoEdit", "DESFAZER", new Vector2(150f, 50f)).GetComponent<Button>();
            redoButton = CreateButton(editPanel.transform, "RedoEdit", "REFAZER", new Vector2(150f, 50f)).GetComponent<Button>();
            SetAnchors(undoButton.GetComponent<RectTransform>(), new Vector2(0.08f, 0.04f), new Vector2(0.45f, 0.14f), Vector2.zero, Vector2.zero);
            SetAnchors(redoButton.GetComponent<RectTransform>(), new Vector2(0.55f, 0.04f), new Vector2(0.92f, 0.14f), Vector2.zero, Vector2.zero);

            feedbackText = CreateText(menuRoot.transform, "", 22, TextAlignmentOptions.Center, new Vector2(0.05f, 0.13f), new Vector2(0.95f, 0.21f));
            feedbackText.gameObject.SetActive(false);
            _feedbackText = feedbackText;

            confirmButton = CreateButton(menuRoot.transform, "ConfirmPlacement", "CONFIRMAR", new Vector2(160f, 55f)).GetComponent<Button>();
            cancelButton = CreateButton(menuRoot.transform, "CancelPlacement", "CANCELAR", new Vector2(160f, 55f)).GetComponent<Button>();
            SetAnchors(confirmButton.GetComponent<RectTransform>(), new Vector2(0.05f, 0.03f), new Vector2(0.47f, 0.12f), Vector2.zero, Vector2.zero);
            SetAnchors(cancelButton.GetComponent<RectTransform>(), new Vector2(0.53f, 0.03f), new Vector2(0.95f, 0.12f), Vector2.zero, Vector2.zero);

            SelectFurnitureTab();
        }

        private void SetMenuVisible(bool visible)
        {
            if (menuRoot != null) menuRoot.SetActive(visible);
            if (toggleButtonObject != null) toggleButtonObject.SetActive(true);
        }

        private static void ClearContent(Transform content)
        {
            if (content == null) return;
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(child);
                else UnityEngine.Object.DestroyImmediate(child);
            }
        }

        private GameObject CreateCardRoot(string name, Transform parent)
        {
            GameObject root = CreateUiObject(name, parent);
            Image background = root.AddComponent<Image>();
            background.color = new Color(0.13f, 0.16f, 0.21f, 1f);
            var highlight = root.AddComponent<CatalogCardHighlight>();
            highlight.background = background;
            if (_roundedSprite != null)
            {
                background.sprite = _roundedSprite;
                background.type = Image.Type.Sliced;
            }
            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.minHeight = 150f;
            layout.preferredHeight = 150f;
            layout.preferredWidth = 300f;
            return root;
        }

        private static Image CreateCardImage(Transform parent, Sprite sprite)
        {
            GameObject imageObject = CreateUiObject("Preview", parent);
            Image image = imageObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            SetAnchors(imageObject.GetComponent<RectTransform>(), new Vector2(0.04f, 0.12f), new Vector2(0.38f, 0.88f), Vector2.zero, Vector2.zero);
            image.enabled = sprite != null;
            return image;
        }

        private static TMP_Text CreateCardText(Transform parent, string text)
        {
            return CreateText(parent, text, 24, TextAlignmentOptions.Left, new Vector2(0.42f, 0.2f), new Vector2(0.95f, 0.8f));
        }

        private static Transform CreateContent(Transform parent, string name)
        {
            GameObject viewport = CreateUiObject(name + "Viewport", parent);
            SetAnchors(viewport.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            viewport.AddComponent<RectMask2D>();

            GameObject content = CreateUiObject(name, viewport.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = parent.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            return content.transform;
        }

        private GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject panel = CreateUiObject(name, parent);
            Image image = panel.AddComponent<Image>();
            image.color = color;
            if (_roundedSprite != null)
            {
                image.sprite = _roundedSprite;
                image.type = Image.Type.Sliced;
            }
            return panel;
        }

        private GameObject CreateButton(Transform parent, string name, string label, Vector2 size)
        {
            GameObject buttonObject = CreateUiObject(name, parent);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.18f, 0.28f, 0.4f, 1f);
            if (_roundedSprite != null)
            {
                image.sprite = _roundedSprite;
                image.type = Image.Type.Sliced;
            }
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            CreateText(buttonObject.transform, label, 22, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            buttonObject.GetComponent<RectTransform>().sizeDelta = size;
            return buttonObject;
        }

        private TMP_InputField CreateInputField(Transform parent, string name, string placeholder, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject root = CreateUiObject(name, parent);
            SetAnchors(root.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = root.AddComponent<Image>();
            image.color = new Color(0.12f, 0.15f, 0.2f, 1f);
            if (_roundedSprite != null)
            {
                image.sprite = _roundedSprite;
                image.type = Image.Type.Sliced;
            }

            TMP_InputField input = root.AddComponent<TMP_InputField>();
            input.contentType = TMP_InputField.ContentType.DecimalNumber;
            input.text = "1.0";

            TMP_Text valueText = CreateText(root.transform, "1.0", 20, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            valueText.raycastTarget = false;
            input.textComponent = valueText;

            TMP_Text placeholderText = CreateText(root.transform, placeholder, 16, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            placeholderText.color = new Color(0.65f, 0.7f, 0.75f, 1f);
            placeholderText.raycastTarget = false;
            input.placeholder = placeholderText;
            return input;
        }

        private static TMP_Text CreateText(Transform parent, string text, float fontSize, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject textObject = CreateUiObject("Text", parent);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            TMP_Text label = textObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        private Sprite CreateRoundedSprite()
        {
            const int size = 64;
            const int radius = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "CatalogRoundedRectTexture";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = (x >= radius && x < size - radius) || (y >= radius && y < size - radius);
                    if (!inside)
                    {
                        Vector2 corner = new Vector2(x < radius ? radius : size - radius - 1,
                            y < radius ? radius : size - radius - 1);
                        inside = Vector2.Distance(new Vector2(x, y), corner) <= radius;
                    }
                    pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.DontSave;

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            sprite.name = "CatalogRoundedRectSprite";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject objectRoot = new GameObject(name, typeof(RectTransform));
            objectRoot.transform.SetParent(parent, false);
            return objectRoot;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 size, Vector2 position)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = position;
            rect.offsetMax = position + size;
        }

        private static void SetStructureValue(TMP_InputField input, float value)
        {
            if (input != null) input.text = value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static float ReadStructureValue(TMP_InputField input, float fallback)
        {
            if (input == null || !float.TryParse(input.text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value)) return fallback;
            return Mathf.Max(0.05f, value);
        }

        private static string SafeName(string value)
        {
            if (string.IsNullOrEmpty(value)) return "Item";
            return value.Replace(" ", "_").Replace("/", "_").Replace("\\", "_");
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem));
                eventSystem = eventObject.GetComponent<EventSystem>();
            }

            Type xrModuleType = FindType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
            if (xrModuleType != null)
            {
                if (eventSystem.GetComponent(xrModuleType) == null)
                {
                    eventSystem.gameObject.AddComponent(xrModuleType);
                }

                foreach (var module in eventSystem.GetComponents<BaseInputModule>())
                {
                    if (module != null && module.GetType() != xrModuleType)
                    {
                        UnityEngine.Object.Destroy(module);
                    }
                }
            }
        }

        private static Component AddComponentByType(GameObject target, string fullTypeName)
        {
            Type type = FindType(fullTypeName);
            return type != null ? target.AddComponent(type) : null;
        }

        private static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }
}
