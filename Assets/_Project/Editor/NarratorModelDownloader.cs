using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace FreeWarlockPacts.EditorTools
{
    /// <summary>
    /// Menu "FWP > Narratore": scarica il modello del narratore integrato in Assets/StreamingAssets,
    /// da dove finisce dentro la build. Il file è grande (GB) e non va su git (è in .gitignore).
    /// </summary>
    public static class NarratorModelDownloader
    {
        private const string Base = "https://huggingface.co/unsloth/";

        [MenuItem("FWP/Narratore/Scarica modello consigliato (Qwen 3.5 4B, ~2,7 GB)")]
        private static void Download4B() => Download(Base + "Qwen3.5-4B-GGUF/resolve/main/Qwen3.5-4B-Q4_K_M.gguf", "Qwen3.5-4B-Q4_K_M.gguf");

        [MenuItem("FWP/Narratore/Scarica modello leggero (Qwen 3.5 2B, ~1,3 GB)")]
        private static void Download2B() => Download(Base + "Qwen3.5-2B-GGUF/resolve/main/Qwen3.5-2B-Q4_K_M.gguf", "Qwen3.5-2B-Q4_K_M.gguf");

        [MenuItem("FWP/Narratore/Apri la cartella StreamingAssets")]
        private static void OpenFolder()
        {
            Directory.CreateDirectory(Application.streamingAssetsPath);
            EditorUtility.RevealInFinder(Application.streamingAssetsPath);
        }

        private static UnityWebRequest _request;
        private static string _target;
        private static string _partial;

        private static void Download(string url, string fileName)
        {
            if (_request != null)
            {
                EditorUtility.DisplayDialog("Narratore", "Sto già scaricando un modello.", "Ok");
                return;
            }
            Directory.CreateDirectory(Application.streamingAssetsPath);
            _target = Path.Combine(Application.streamingAssetsPath, fileName);
            if (File.Exists(_target) && !EditorUtility.DisplayDialog("Narratore", fileName + " c'è già. Lo scarico di nuovo?", "Sì", "No"))
                return;
            _partial = _target + ".part";
            _request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(_partial) { removeFileOnAbort = true } };
            _request.SendWebRequest();
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (_request == null) return;
            var mb = _request.downloadedBytes / (1024f * 1024f);
            var name = Path.GetFileName(_target);
            if (!_request.isDone)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Narratore", $"Scarico {name}: {mb:0} MB", _request.downloadProgress))
                {
                    _request.Abort();
                    Finish("Download annullato.");
                }
                return;
            }

            if (_request.result != UnityWebRequest.Result.Success)
            {
                Finish("Download fallito: " + _request.error);
                return;
            }
            _request.Dispose();
            _request = null;
            if (File.Exists(_target)) File.Delete(_target);
            File.Move(_partial, _target);
            Finish($"{name} è in StreamingAssets ({mb:0} MB). Avvia il gioco: in Opzioni il narratore deve essere su \"Integrato\".");
            AssetDatabase.Refresh();
        }

        private static void Finish(string message)
        {
            EditorApplication.update -= Poll;
            EditorUtility.ClearProgressBar();
            _request?.Dispose();
            _request = null;
            Debug.Log("[FWP] " + message);
            EditorUtility.DisplayDialog("Narratore", message, "Ok");
        }
    }
}
