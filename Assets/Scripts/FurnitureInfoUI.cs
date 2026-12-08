using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controla o painel flutuante 3D (World Space Canvas) que mostra a ficha técnica do móvel.
/// Coloque este script no objeto Canvas do painel de informações.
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
    [Tooltip("Altura acima do móvel onde o painel vai aparecer (em metros)")]
    public Vector3 offsetAboveObject = new Vector3(0f, 1.3f, 0f);

    [Tooltip("Se marcado, o painel sempre gira para olhar para o usuário")]
    public bool faceCamera = true;

    private Transform _cameraTransform;
    private Transform _currentTarget;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Aumenta a nitidez do texto em Canvas World Space para VR
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.dynamicPixelsPerUnit = 20f;
        }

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
    /// Exibe o painel acima do móvel selecionado com suas informações.
    /// </summary>
    public void Show(FurnitureData data)
    {
        if (data == null) return;

        _currentTarget = data.transform;

        if (titleText != null) titleText.text = data.furnitureName;
        if (brandText != null) brandText.text = $"Marca: {data.brand}";
        if (dimensionsText != null) dimensionsText.text = $"Dimensões: {data.dimensions}";
        if (priceText != null) priceText.text = $"Valor: {data.price}";
        if (descriptionText != null) descriptionText.text = data.description;

        transform.position = _currentTarget.position + offsetAboveObject;

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    /// <summary>
    /// Fecha o painel de informações. Conecte este método ao botão "Fechar" da UI.
    /// </summary>
    public void Hide()
    {
        _currentTarget = null;

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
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
            // Remove módulos antigos incompatíveis, se existirem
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
