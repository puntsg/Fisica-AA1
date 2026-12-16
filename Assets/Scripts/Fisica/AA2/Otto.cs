using UnityEngine;

public class Otto : MonoBehaviour
{
    [SerializeField] GameObject Spiderman;
    [SerializeField] float distanceToCatch;

    [SerializeField] GameObject topLeftTarget;
    [SerializeField] GameObject topRightTarget;
    Vec3 originalTopLeftPos, originalTopRightPos;
    bool isCatching = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        originalTopLeftPos = Vec3.Convert(topLeftTarget.transform.localPosition);
        originalTopRightPos = Vec3.Convert(topRightTarget.transform.localPosition);
    }

    private void Update()
    {
        if (Vec3.Distance(Vec3.Convert(this.transform.position), Vec3.Convert(Spiderman.transform.position)) <= distanceToCatch)
        {
            topLeftTarget.transform.position = Spiderman.transform.position;
            topRightTarget.transform.position = Spiderman.transform.position;
            isCatching = true;
        }
        else if (isCatching)
        {
            topRightTarget.transform.localPosition = Vec3.Convert(originalTopRightPos);
            topLeftTarget.transform.localPosition = Vec3.Convert(originalTopLeftPos);
            isCatching = false;
        }
    }
}
