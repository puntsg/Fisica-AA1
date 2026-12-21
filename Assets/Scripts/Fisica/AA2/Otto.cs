using UnityEngine;

public class Otto : MonoBehaviour
{
    [SerializeField] GameObject Spiderman;
    [SerializeField] float distanceToCatch;

    [SerializeField] GameObject topLeftTarget;
    [SerializeField] GameObject topRightTarget;
    Vec3 originalTopLeftPos, originalTopRightPos;
    bool isCatching = false;
    [SerializeField] float moveSpeed = 3f;

    [Header("Patas")]
    [SerializeField] GameObject bottomLeftTarget;
    [SerializeField] GameObject bottomRightTarget;
    [SerializeField] float stepDistance = 0.3f;
    [SerializeField] float stepHeight = 0.15f;
    [SerializeField] float stepDuration = 0.15f;

    Transform[] feet;
    Vec3[] offsets = new Vec3[2];
    Vec3[] planted = new Vec3[2];
    Vec3 stepStart;
    int stepping = -1; //Si es -1 es que no hay ninguna pata en el aire, si es 0 es la izquierda y viceversa
    float stepProgress;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        originalTopLeftPos = Vec3.Convert(topLeftTarget.transform.localPosition);
        originalTopRightPos = Vec3.Convert(topRightTarget.transform.localPosition);

        feet = new Transform[] { bottomLeftTarget.transform, bottomRightTarget.transform };
        for (int i = 0; i < 2; i++)
        {
            planted[i] = Vec3.Convert(feet[i].position);
            offsets[i] = planted[i] - Vec3.Convert(transform.position);
        }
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

        Vec3 dir = Move();
        UpdateLegs(dir);
    }

    Vec3 Move()
    {
        Vec3 dir = Vec3.zero;
        if (Input.GetKey(KeyCode.W)) dir = dir + Vec3.backward;
        if (Input.GetKey(KeyCode.S)) dir = dir + Vec3.forward;
        if (Input.GetKey(KeyCode.D)) dir = dir + Vec3.left;
        if (Input.GetKey(KeyCode.A)) dir = dir + Vec3.right;
        dir.Normalize();

        transform.position = Vec3.Convert(Vec3.Convert(transform.position) + dir * (moveSpeed * Time.deltaTime));
        return dir;
    }

    void UpdateLegs(Vec3 dir)
    {
        Vec3 body = Vec3.Convert(transform.position);

        if (stepping == -1)
        {
            //Compruevo si alguna pata esta muy lejos de su posición idle nueva, si esta muy lejos la muevo hacia esa posición
            float left = Vec3.Distance(planted[0], body + offsets[0]);
            float right = Vec3.Distance(planted[1], body + offsets[1]);
            float threshold = dir.GetMagnitude() > 0f ? stepDistance : 0.02f;

            if (left > threshold || right > threshold)
            {
                stepping = left >= right ? 0 : 1;
                stepStart = planted[stepping];
                stepProgress = 0f;
            }
        }
        if (stepping != -1)
        {
            stepProgress += Time.deltaTime / stepDuration;
            if (stepProgress > 1f) stepProgress = 1f;

            Vec3 end = body + offsets[stepping] + dir * stepDistance;
            //Lerp
            planted[stepping] = stepStart + (end - stepStart) * stepProgress;
        }
        float height = stepHeight * stepProgress * (1f - stepProgress);

        for (int i = 0; i < 2; i++)
            feet[i].position = Vec3.Convert(i == stepping ? planted[i] + Vec3.up * height : planted[i]);

        if (stepProgress >= 1f) stepping = -1;
    }
}