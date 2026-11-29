using UnityEngine;
using UnityEngine.SceneManagement;

public class HomePageMenu : MonoBehaviour
{
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnGUI()
    {
        GUI.color = new Color(0.025f, 0.015f, 0.035f, 1f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        if (titleStyle == null)
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.height / 12, 32, 68), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        if (buttonStyle == null)
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };

        GUI.color = new Color(0.88f, 0.12f, 0.20f, 1f);
        GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 90), "Ying: The Soul Slayer", titleStyle);
        GUI.color = new Color(0.82f, 0.82f, 0.88f, 1f);
        GUI.Label(new Rect(0, Screen.height * 0.39f, Screen.width, 32), "SURVIVE THE WAVES. BECOME STRONGER.",
            new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter });

        GUI.color = Color.white;
        float w = Mathf.Min(280f, Screen.width * 0.7f);
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.55f;
        if (GUI.Button(new Rect(x, y, w, 54), "PLAY", buttonStyle))
            SceneManager.LoadScene("Gameplay");
        if (GUI.Button(new Rect(x, y + 68f, w, 46f), "QUIT", buttonStyle))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
