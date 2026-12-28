using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Troca de cena com fade. Cria a si mesmo e some no fim.
    public class SceneFader : MonoBehaviour
    {
        public const string MainMenu = "MainMenuScene", Creation = "CharacterCreationScene", World = "Eldren_Overworld";

        static bool busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => busy = false;

        public static void Load(string scene)
        {
            if (busy) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[Eldren] A cena {scene} não está no Build Settings. Rode Tools > MMORPG > UI & UX > 3.");
                return;
            }
            busy = true;
            var canvas = UIFactory.ScreenCanvas("Fade", null, 1000, true);
            DontDestroyOnLoad(canvas.gameObject);
            var black = UIFactory.Img("Preto", canvas.transform, null, Color.clear).Stretch();
            black.raycastTarget = true; // sem cliques durante a troca
            canvas.gameObject.AddComponent<SceneFader>().StartCoroutine(Run(canvas.gameObject, black, scene));
        }

        static IEnumerator Run(GameObject self, Image black, string scene)
        {
            yield return Fade(black, 0, 1, 0.35f);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync(scene);
            yield return Fade(black, 1, 0, 0.5f);
            busy = false;
            Destroy(self);
        }

        static IEnumerator Fade(Image image, float from, float to, float time)
        {
            for (float t = 0; t < 1; t += Mathf.Min(0.05f, Time.unscaledDeltaTime) / time)
            {
                image.color = new Color(0.04f, 0.06f, 0.09f, Mathf.Lerp(from, to, t));
                yield return null;
            }
            image.color = new Color(0.04f, 0.06f, 0.09f, to);
        }
    }
}
