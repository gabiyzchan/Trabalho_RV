using UnityEditor;
using UnityEngine;

namespace Planta.EditorTools
{
    /// <summary>
    /// Adiciona botões no Inspector do PlantaBuilder para gerar/limpar a planta
    /// dentro do Editor (sem precisar entrar em Play).
    /// </summary>
    [CustomEditor(typeof(PlantaBuilder))]
    public class PlantaBuilderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var builder = (PlantaBuilder)target;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Ferramentas", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Gerar Planta", GUILayout.Height(30)))
                {
                    Undo.RegisterFullObjectHierarchyUndo(builder.gameObject, "Gerar Planta");
                    builder.Build();
                    MarkSceneDirty(builder);
                }

                if (GUILayout.Button("Limpar", GUILayout.Height(30)))
                {
                    Undo.RegisterFullObjectHierarchyUndo(builder.gameObject, "Limpar Planta");
                    Transform existing = builder.transform.Find(builder.generatedRootName);
                    while (existing != null)
                    {
                        Object.DestroyImmediate(existing.gameObject);
                        existing = builder.transform.Find(builder.generatedRootName);
                    }
                    MarkSceneDirty(builder);
                }
            }

            EditorGUILayout.HelpBox(
                "1. Defina um JSON em 'Json File' (TextAsset) ou 'Json Path'.\n" +
                "2. Clique em 'Gerar Planta'.\n" +
                "Projeto em Built-in RP: materiais gerados usam o shader Standard.",
                MessageType.Info);
        }

        private static void MarkSceneDirty(Component c)
        {
            if (!Application.isPlaying)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
            }
        }
    }
}
