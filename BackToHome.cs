using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToHome : MonoBehaviour
{
    public GameUIManager gameUIManager;
    public Setting settingScript;

    private float timer;
    private float backTime;

    private void Start()
    {
        if (settingScript != null)
        {
            backTime = settingScript.BackTime;
        }
    }

    private void Update()
    {
        if (gameUIManager == null) return;

        if (!gameUIManager.IsFirstScene)
        {
            timer += Time.deltaTime;

            if (Input.touchCount > 0 || Input.GetMouseButtonDown(0))
            {
                timer = 0;
            }

            if (timer > backTime)
            {
                timer = 0;
                SceneManager.LoadScene(0);
            }
        }
    }
}