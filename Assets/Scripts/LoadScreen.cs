using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadScreen : MonoBehaviour
{
    public GameObject LoadingScreen;
    public Slider scale;

    public void Loading()
    {
        
        LoadingScreen.SetActive(true);

        StartCoroutine(LoadAsync());
    }

    IEnumerator LoadAsync()
    {
        AsyncOperation loadAsync = SceneManager.LoadSceneAsync("Scenes/SampleScene");

        while (!loadAsync.isDone)
        {
            yield return new WaitForSeconds(0.3f);
            scale.value = 0.15f;
            yield return new WaitForSeconds(0.6f);
            scale.value = 0.45f;
            yield return new WaitForSeconds(0.2f);
            scale.value = 0.8f;
            yield return new WaitForSeconds(0.7f);

            if (loadAsync.progress >= 0.8f)
            {
                scale.value = loadAsync.progress;
            }
            

            if (loadAsync.progress >= 0.9f && !loadAsync.allowSceneActivation)
            {
                
                yield return new WaitForSeconds(1.2f);
            }
            yield return null;
        }
    }
}
