using System;
using Catalog;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controla o botão flutuante 3D acima do móvel selecionado.
/// Quando o Catálogo VR está na cena, exibe apenas o nome do móvel e o botão "Ver Informações",
/// que abre a ficha técnica completa dentro do Catálogo.
/// </summary>
public class FurnitureInfoUI : MonoBehaviour
{
    public static FurnitureInfoUI Instance { get; private set; }

    [Header("Referências do Painel (Arraste os objetos da UI)")]
    [Tooltip("Objeto pai do painel que será ligado/desligado")]
    public GameObject panelRoot;

    public TMP_Text titleText;
    public TMP_Text brandText;
    public TMP_Text dimensionsText;
    public TMP_Text priceText;
    public TMP_Text descriptionText;

    [Header("Posicionamento Automático")]
    [Tooltip("Altura acima do móvel onde o botão vai aparecer (em metros)")]
    public Vector3 offsetAboveObject = new Vector3(0f, 1.3f, 0f);

    [Tooltip("Se marcado, o painel sempre gira para olhar para o usuário")]
    public bool faceCamera = true;

    private Transform _cameraTransform;
    private Transform _currentTarget;
    private FurnitureData _currentData;
    private Button _openCatalogButton;
    private Button _deleteObjectButton;
    private RectTransform _canvasRect;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _canvasRect = GetComponent<RectTransform>();

        // Aumenta a nitidez do texto em Canvas World Space para VR
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.dynamicPixelsPerUnit = 20f;
        }

        EnsureOpenCatalogButton();
        EnsureDeleteObjectButton();
        EnsureXREventSystem();

        if (Camera.main != null)
        {
            _cameraTransform = Camera.main.transform;
        }

        Hide();
    }

    private void LateUpdate()
    {
        if (panelRoot == null || !panelRoot.activeSelf)
        {
            return;
        }

        // Acompanha o móvel caso ele seja movido pelo usuário
        if (_currentTarget != null)
        {
            transform.position = _currentTarget.position + offsetAboveObject;
        }

        if (!faceCamera)
        {
            return;
        }

        if (_cameraTransform == null && Camera.main != null)
        {
            _cameraTransform = Camera.main.transform;
        }

        if (_cameraTransform != null)
        {
            // Mantém o painel legível de frente para a câmera do usuário
            Vector3 directionAwayFromCamera = transform.position - _cameraTransform.position;
            directionAwayFromCamera.y = 0f;

            if (directionAwayFromCamera.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(directionAwayFromCamera);
            }
        }
    }

    /// <summary>
    /// Exibe o botão compacto "Ver Informações" acima do móvel selecionado.
    /// </summary>
    public void Show(FurnitureData data)
    {
        if (data == null) return;

        _currentData = data;
        _currentTarget = data.transform;

        if (titleText != null) titleText.text = data.furnitureName;

        bool hasCatalog = CatalogMenuController.Instance != null;
        if (_openCatalogButton != null)
        {
            _openCatalogButton.gameObject.SetActive(hasCatalog);
        }

        // Se o Catálogo VR existe, oculta os detalhes do card flutuante para deixá-lo compacto
        if (brandText != null) brandText.gameObject.SetActive(!hasCatalog);
        if (dimensionsText != null) dimensionsText.gameObject.SetActive(!hasCatalog);
        if (priceText != null) priceText.gameObject.SetActive(!hasCatalog);
        if (descriptionText != null) descriptionText.gameObject.SetActive(!hasCatalog);

        if (_canvasRect != null)
        {
            _canvasRect.sizeDelta = hasCatalog ? new Vector2(420f, 245f) : new Vector2(520f, 415f);
        }

        if (!hasCatalog)
        {
            if (brandText != null) brandText.text = $"Marca: {data.brand}";
            if (dimensionsText != null) dimensionsText.text = $"Dimensões: {data.dimensions}";
            if (priceText != null) priceText.text = $"Valor: {data.price}";
            if (descriptionText != null) descriptionText.text = data.description;
        }

        transform.position = _currentTarget.position + offsetAboveObject;

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    /// <summary>
    /// Abre os detalhes do móvel selecionado dentro do Catálogo VR e fecha este botão flutuante.
    /// </summary>
    public void OpenInCatalog()
    {
        if (_currentData != null && CatalogMenuController.Instance != null)
        {
            CatalogMenuController.Instance.ShowFurnitureDetails(_currentData);
        }

        Hide();
    }

    /// <summary>
    /// Remove o móvel selecionado da cena e fecha o painel.
    /// </summary>
    public void DeleteCurrentObject()
    {
        if (_currentData != null)
        {
            string objName = _currentData.furnitureName;
            Destroy(_currentData.gameObject);
            if (CatalogMenuController.Instance != null)
            {
                CatalogMenuController.Instance.ShowFeedback($"'{objName}' removido da cena.");
            }
        }

        Hide();
    }

    /// <summary>
    /// Fecha o botão/painel flutuante.
    /// </summary>
    public void Hide()
    {
        _currentTarget = null;
        _currentData = null;

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void EnsureOpenCatalogButton()
    {
        if (panelRoot == null) return;

        Transform existing = panelRoot.transform.Find("OpenCatalogInfoButton");
        if (existing != null)
        {
            _openCatalogButton = existing.GetComponent<Button>();
            return;
        }

        GameObject btnGo = new GameObject("OpenCatalogInfoButton");
        btnGo.transform.SetParent(panelRoot.transform, false);

        // Coloca logo abaixo do título, antes dos demais itens
        if (titleText != null && titleText.transform.parent == panelRoot.transform)
        {
            btnGo.transform.SetSiblingIndex(titleText.transform.GetSiblingIndex() + 1);
        }

        RectTransform rect = btnGo.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(280f, 48f);

        Image img = btnGo.AddComponent<Image>();
        img.color = new Color(0.18f, 0.52f, 0.85f, 1f);

        _openCatalogButton = btnGo.AddComponent<Button>();
        _openCatalogButton.onClick.AddListener(OpenInCatalog);

        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform txtRect = txtGo.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "Ver Informações";
        tmp.fontSize = 22;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
    }

    private void EnsureDeleteObjectButton()
    {
        if (panelRoot == null) return;

        Transform existing = panelRoot.transform.Find("DeleteObjectButton");
        if (existing != null)
        {
            _deleteObjectButton = existing.GetComponent<Button>();
            return;
        }

        GameObject btnGo = new GameObject("DeleteObjectButton");
        btnGo.transform.SetParent(panelRoot.transform, false);

        if (_openCatalogButton != null && _openCatalogButton.transform.parent == panelRoot.transform)
        {
            btnGo.transform.SetSiblingIndex(_openCatalogButton.transform.GetSiblingIndex() + 1);
        }

        RectTransform rect = btnGo.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(280f, 44f);

        Image img = btnGo.AddComponent<Image>();
        img.color = new Color(0.65f, 0.22f, 0.12f, 1f);

        _deleteObjectButton = btnGo.AddComponent<Button>();
        _deleteObjectButton.onClick.AddListener(DeleteCurrentObject);

        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform txtRect = txtGo.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "Apagar Objeto";
        tmp.fontSize = 21;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
    }

    private void EnsureXREventSystem()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            es = esGo.AddComponent<EventSystem>();
        }

        Type xrInputType = FindType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
        if (xrInputType != null && es.GetComponent(xrInputType) == null)
        {
            var oldStandalone = es.GetComponent<StandaloneInputModule>();
            if (oldStandalone != null) Destroy(oldStandalone);

            es.gameObject.AddComponent(xrInputType);
        }
    }

    private static Type FindType(string fullName)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }
}
