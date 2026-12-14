using UnityEngine;

public class Spidey : MonoBehaviour
{
    [SerializeField] GameObject otto;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.rotation = CustomQuaternion.Convert(Rotator.LookAt(this.gameObject, otto));
    }
}
