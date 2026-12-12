using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Planta;

namespace Catalog
{
    /// <summary>
    /// Painel numérico simples para elementos selecionados da planta.
    /// </summary>
    public class PlantaElementInspectorUI : MonoBehaviour
    {
        public TMP_Text titleText;
        public TMP_InputField heightInput;
        public TMP_InputField thicknessInput;
        public TMP_InputField elevationInput;
        public Button applyButton;
        public PlantaElementEditorController editor;

        private PlantaElementHandle _selected;

        public void Bind(PlantaElementHandle handle)
        {
            _selected = handle;
            if (handle == null)
            {
                if (titleText != null) titleText.text = "Nenhum elemento selecionado";
                return;
            }

            if (titleText != null) titleText.text = handle.elementType + " / " + handle.elementId;
            SetInput(heightInput, GetHeight(handle));
            SetInput(thicknessInput, GetThickness(handle));
            SetInput(elevationInput, GetElevation(handle));
        }

        public void Apply()
        {
            if (_selected == null || editor == null) return;
            editor.ApplyInspectorValues(
                ReadInput(heightInput, GetHeight(_selected)),
                ReadInput(thicknessInput, GetThickness(_selected)),
                ReadInput(elevationInput, GetElevation(_selected)));
        }

        private static float GetHeight(PlantaElementHandle handle)
        {
            if (handle.wallData != null) return handle.wallData.height;
            if (handle.stairData != null) return handle.stairData.end_elevation;
            return 0f;
        }

        private static float GetThickness(PlantaElementHandle handle)
        {
            if (handle.wallData != null) return handle.wallData.thickness;
            if (handle.floorData != null) return handle.floorData.thickness;
            if (handle.stairData != null) return handle.stairData.thickness;
            return 0f;
        }

        private static float GetElevation(PlantaElementHandle handle)
        {
            if (handle.wallData != null) return handle.wallData.elevation;
            if (handle.floorData != null) return handle.floorData.elevation;
            if (handle.stairData != null) return handle.stairData.start_elevation;
            return 0f;
        }

        private static void SetInput(TMP_InputField input, float value)
        {
            if (input != null) input.text = value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static float ReadInput(TMP_InputField input, float fallback)
        {
            if (input == null || !float.TryParse(input.text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value)) return fallback;
            return value;
        }
    }
}
