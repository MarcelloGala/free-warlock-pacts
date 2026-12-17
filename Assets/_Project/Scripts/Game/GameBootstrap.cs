using UnityEngine;

namespace FreeWarlockPacts.Game
{
    /// <summary>
    /// Avvio automatico: premi Play in qualsiasi scena (anche vuota) e il gioco parte.
    /// Se nella scena c'è già un GameController, non ne crea un altro.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindFirstObjectByType<GameController>() != null) return;

            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.07f, 0.11f);
            }

            var go = new GameObject("Free Warlock Pacts");
            go.AddComponent<GameController>();
        }
    }
}
