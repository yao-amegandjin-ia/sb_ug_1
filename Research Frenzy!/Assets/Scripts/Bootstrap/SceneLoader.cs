using System.Collections.Generic;
using System.Linq;
using Interfaces;
using UI.HUDScreens;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bootstrap
{
    /// <summary>
    /// Loads the game scenes additively on startup.
    /// </summary>
    public class SceneLoader
    {
        // Loading a scene takes time, so it's async: the game keeps running frames while it waits.
        private const int MaxFramesToWaitForUI = 300;

        /// <summary>
        /// Loads the UI scene, waits for the start screen, then loads the lab behind it.
        /// Returns (lab, UI) in that order.
        /// </summary>
        public async Awaitable<(ISceneInitializable first, ISceneInitializable second)> AddScenes()
        {
            string name = "UI";
            await SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
            Scene uiScene = SceneManager.GetSceneByName(name);
            ISceneInitializable ui = uiScene.IsValid() ? findInterfaceInScene(uiScene) : null;

            // wait until the start screen has actually been built and drawn
            await WaitForGameUI(uiScene);

            // then the lab, hidden behind the start screen
            name = "Research_Lab";
            await SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
            Scene labScene = SceneManager.GetSceneByName(name);
            ISceneInitializable lab = labScene.IsValid() ? findInterfaceInScene(labScene) : null;

            if (labScene.IsValid()) SceneManager.SetActiveScene(labScene);
            return (lab, ui);
        }
        
        private async Awaitable WaitForGameUI(Scene uiScene)
        {
            GameUIPanel panel = null;
            if (uiScene.IsValid())
            {
                foreach (GameObject root in uiScene.GetRootGameObjects())
                {
                    panel = root.GetComponentInChildren<GameUIPanel>(true);
                    if (panel != null) break;
                }
            }

            if (panel == null)
            {
                Debug.LogWarning("SceneLoader: no GameUIPanel in the UI scene, so the lab loads without waiting for the start screen.");
                return;
            }

            int frames = 0;
            while (!panel.IsReady && frames < MaxFramesToWaitForUI)
            {
                await Awaitable.NextFrameAsync();
                frames++;
            }
            if (!panel.IsReady)
                Debug.LogWarning("SceneLoader: the GameUI wasn't ready in time. Loading the lab anyway.");

            // one more frame so the start screen is drawn at least once before the lab appears behind it
            await Awaitable.NextFrameAsync();
        }

        private ISceneInitializable findInterfaceInScene(Scene scene)
        {
            GameObject[] rootObjects = scene.GetRootGameObjects();
            return rootObjects.Select(root => root.GetComponentInChildren<ISceneInitializable>(true))
                .FirstOrDefault(found => found != null);
        }
    }
}
