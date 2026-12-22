using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>Starts the game from an empty scene, so there are no prefabs or scene links to break.</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (UnityEngine.Object.FindObjectOfType<GameManager>() != null)
            {
                return;
            }
            GameObject go = new GameObject("JunkyardGarage");
            go.AddComponent<GameManager>();
        }
    }
}
