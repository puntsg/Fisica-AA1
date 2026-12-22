using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AA2Menu : MonoBehaviour
{
    public Spidey spidey;
    public Otto otto;
    public Button button;
    public static AA2Menu instance;
    
    void Awake() {  instance = this; }

    void Start()
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(delegate () { SceneManager.LoadScene(SceneManager.GetActiveScene().name); });
        button.gameObject.SetActive(false);
    }
    public void EnterButton()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        button.gameObject.SetActive(true);
        spidey.enabled = false;
        otto.enabled = false;
    }
}
