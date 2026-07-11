using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    public float minimumLoadTime = 3f;

    void Start()
    {
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        float startTime = Time.time;

        AsyncOperation load = SceneManager.LoadSceneAsync("MainScene");
        load.allowSceneActivation = false;

        while (!load.isDone)
        {
            float progress = Mathf.Clamp01(load.progress / 0.9f);

            Debug.Log("Loading: " + (progress * 100) + "%");

            // Wait until loading is done AND minimum time has passed
            if (load.progress >= 0.9f && Time.time - startTime >= minimumLoadTime)
            {
                load.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}