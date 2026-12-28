using UnityEngine;

public class Laser : MonoBehaviour
{
    AABB collider;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        collider = GetComponent<AABB>();
        collider.oncollisionEntrer.AddListener(delegate(GameObject collidedObject){
            if(collidedObject.GetComponent<AABB>().collisionTag == "Drone")
                Debug.Log("Laser just hitted drone");

        });
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
