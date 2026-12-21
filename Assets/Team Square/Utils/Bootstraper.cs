using UnityEngine;
using UnityEngine.SceneManagement;

public class Bootstraper : MonoBehaviour
{
    private const string INIT_SCENE = "InitScene";
    private const string MENU_SCENE = "MenuScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static async void Init()
    {
        if (GameConfig.Instance.cheatSettings.disableBootStrapper) return;

        Scene currentScene = SceneManager.GetActiveScene();

        if (currentScene.name != INIT_SCENE)
        {
            foreach (GameObject obj in FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                obj.SetActive(false);

            await SceneManager.LoadSceneAsync(INIT_SCENE);
        }
        else
        {
            await Awaitable.NextFrameAsync();
        }

        LoadSceneAfterInit();
    }

    private static void LoadSceneAfterInit()
    {
        GameFlow.Instance.Boot();
    }
}
