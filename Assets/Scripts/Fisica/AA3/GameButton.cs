using UnityEngine;
using UnityEngine.Events;

public class GameButton : MonoBehaviour
{
    public UnityEvent onButtonPressed;
    public UnityEvent onButtonReleased;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    Material mat;
    bool pressed = false;
    void Start()
    {
        mat = this.transform.GetChild(0).GetComponent<Renderer>().material;
        AABB collider = GetComponent<AABB>();
        collider.oncollisionEntrer.AddListener(delegate (GameObject collidedObject) {
            if (!pressed && collidedObject.GetComponent<AABB>().collisionTag == "Drone")
            {
                pressed = true;
                mat.color = Color.green;
                onButtonPressed.Invoke();
            }
        });
        collider.oncollisionExit.AddListener(delegate (GameObject collidedObject) {
            if (pressed && !collider.collidedObjects.Exists(go => go.GetComponent<AABB>().collisionTag == "Drone"))
            {
                pressed = false;
                mat.color = Color.red;
                onButtonReleased.Invoke();
            }
        });
    }
}
