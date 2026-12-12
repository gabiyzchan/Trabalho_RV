using UnityEngine;
using Planta;

/// <summary>
/// Armazena a ficha técnica de um móvel ou objeto 3D do projeto.
/// Anexe este script em cada móvel e preencha os campos no Inspector.
/// </summary>
public class FurnitureData : MonoBehaviour
{
    [Header("Ficha Técnica do Objeto")]
    [Tooltip("Nome do móvel (ex: Cadeira de Jantar)")]
    public string furnitureName = "Nome do Móvel";

    [Tooltip("Marca ou designer (ex: Tok&Stok / Marca X)")]
    public string brand = "Marca / Designer";

    [Tooltip("Dimensões reais em cm ou m (ex: 55 x 52 x 82 cm)")]
    public string dimensions = "00 x 00 x 00 cm";

    [Tooltip("Preço estimado ou referência (ex: R$ 1.290,00)")]
    public string price = "R$ 0,00";

    [TextArea(2, 4)]
    [Tooltip("Descrição, acabamento ou link de referência")]
    public string description = "Acabamento em madeira e tecido.";

    [Header("Posicionamento em superfícies")]
    [Tooltip("Faces onde este móvel pode ser colocado: Horizontal, Vertical ou Both")]
    public PlacementOrientationFlags placementSurface = PlacementOrientationFlags.Horizontal;

    [Tooltip("Folga em metros entre o móvel e a superfície")]
    public float surfaceOffset = 0.004f;

    [Tooltip("Eixo local do prefab que deve apontar para fora da parede")]
    public Vector3 wallLocalForward = Vector3.forward;

    [Tooltip("Permite girar livremente o móvel no plano de uma parede")]
    public bool allowWallRollRotation = false;

    /// <summary>
    /// Abre o painel de informações na cena exibindo os dados deste móvel.
    /// Conecte este método ao evento Select Entered ou Activated no XR Interactable.
    /// </summary>
    public void OpenInfoCard()
    {
        if (FurnitureInfoUI.Instance == null)
        {
            Debug.LogWarning("FurnitureInfoUI não encontrado na cena! Adicione o painel de informações primeiro.");
            return;
        }

        FurnitureInfoUI.Instance.Show(this);
    }
}
