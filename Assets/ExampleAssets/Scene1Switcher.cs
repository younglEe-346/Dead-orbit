using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Scene1Switcher : MonoBehaviour
{
    public void playScene2(string SceneName)
    {
        SceneManager.LoadScene(SceneName);
    }
}
