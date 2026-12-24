using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Button target for menu navigation.</summary>
public class SceneChanger : MonoBehaviour
{
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
