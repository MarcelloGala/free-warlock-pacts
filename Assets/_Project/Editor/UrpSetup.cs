#if FWP_URP
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FreeWarlockPacts.EditorTools
{
    /// <summary>
    /// Accende URP da solo alla prima apertura del progetto (serve alle scene 3D): crea gli asset in Assets/_Project/Rendering
    /// e li assegna in Graphics. Non tocca niente se URP è già configurato. Si può rifare da FWP > Grafica > Configura URP.
    /// </summary>
    [InitializeOnLoad]
    public static class UrpSetup
    {
        private const string Folder = "Assets/_Project/Rendering";
        private const string AssetPath = Folder + "/FwpUrp.asset";
        private const string RendererPath = Folder + "/FwpUrpRenderer.asset";
        private const string PostPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        static UrpSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)) Configure();
            };
        }

        [MenuItem("FWP/Grafica/Configura URP")]
        public static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[FWP] Ferma il gioco prima di configurare URP.");
                return;
            }
            var post = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostPath);
            if (post == null) Debug.LogWarning("[FWP] Dati degli effetti di URP non trovati: niente sfocatura e aloni. " + PostPath);

            if (!Directory.Exists(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            if (post != null) renderer.postProcessData = post;
            EditorUtility.SetDirty(renderer);

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (urp == null)
            {
                urp = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                AssetDatabase.CreateAsset(urp, AssetPath);
            }
            urp.supportsHDR = true;
            urp.supportsCameraDepthTexture = true;
            urp.msaaSampleCount = 1;
            urp.shadowDistance = 45f;
            urp.shadowCascadeCount = 1;
            urp.mainLightShadowmapResolution = 4096;
            // Il renderer e le ombre si leggono soltanto da codice: si scrivono nell'asset.
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list == null) Debug.LogWarning("[FWP] URP: elenco dei renderer non trovato in questa versione.");
            else
            {
                if (list.arraySize == 0) list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            }
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetBool(so, "m_SoftShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            // I livelli di qualità con un loro asset vincono su quello generale: si toglie, così vale il nostro.
            QualitySettings.renderPipeline = null;
            // Luci e aloni vanno calcolati in spazio lineare.
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("[FWP] URP configurato: le scene di viaggio sono in 3D.");
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
            else Debug.LogWarning($"[FWP] URP: impostazione {name} non trovata in questa versione.");
        }
    }
}
#endif
