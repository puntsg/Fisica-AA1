using UnityEngine;

public class Otto : MonoBehaviour
{
    [SerializeField] GameObject Spiderman;
    [SerializeField] GameObject Camera;
    float cameraAngle = -90f;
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

    [Header("Arms")]
    [SerializeField] float reachDistance = 1f;
    [SerializeField] float armSpeed = 8f;
    [SerializeField] AABB leftHand;
    [SerializeField] AABB rightHand;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        originalTopLeftPos = Vec3.Convert(topLeftTarget.transform.localPosition);
        originalTopRightPos = Vec3.Convert(topRightTarget.transform.localPosition);

        feet = new Transform[] { bottomLeftTarget.transform, bottomRightTarget.transform };
        for (int i = 0; i < 2; i++)
        {
            planted[i] = Vec3.Convert(feet[i].position);
            //offsets[i] = planted[i] - Vec3.Convert(transform.position);
            offsets[i] = Vec3.Convert(feet[i].localPosition);
        }

        //Esto es para que el retón no escape de la pantalla, ni caso
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        //if (Vec3.Distance(Vec3.Convert(this.transform.position), Vec3.Convert(Spiderman.transform.position)) <= distanceToCatch)
        //{
        //    topLeftTarget.transform.position = Spiderman.transform.position;
        //    topRightTarget.transform.position = Spiderman.transform.position;
        //    isCatching = true;
        //}
        //else if (isCatching)
        //{
        //    topRightTarget.transform.localPosition = Vec3.Convert(originalTopRightPos);
        //    topLeftTarget.transform.localPosition = Vec3.Convert(originalTopLeftPos);
        //    isCatching = false;
        //}
        Rotate();
        Vec3 dir = Move();
        UpdateLegs(dir);
        MoveArm(topLeftTarget.transform, originalTopLeftPos, 0);
        MoveArm(topRightTarget.transform, originalTopRightPos, 1);
        if (leftHand.collidedObjects.Contains(Spiderman) || rightHand.collidedObjects.Contains(Spiderman))
            AA2Menu.instance.EnterButton();
    }
    void Rotate()
    {
        Vector2 mouseInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        float angle = mouseInput.x * Time.deltaTime;
        CustomQuaternion turn = CustomQuaternion.FromEuler(Vec3.up * angle);
        transform.rotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(turn, CustomQuaternion.Convert(transform.rotation)));

        //Rotación de la camara
        cameraAngle += mouseInput.y * 2f;
        if (cameraAngle < -125f)
            cameraAngle = -125f;
        else if (cameraAngle > -65f)
            cameraAngle = -65f;
        Camera.transform.localRotation = CustomQuaternion.Convert(CustomQuaternion.FromEuler(new Vec3(cameraAngle, 0, 180) * Mathf.PI / 180f));
    }
    void MoveArm(Transform arm, Vec3 originPos, int mouseButton)
    {
        Vec3 currentPosition = Vec3.Convert(arm.position);
        //Lo pongo en la posición Idle
        arm.localPosition = Vec3.Convert(originPos);
        Vec3 finalPosition = Vec3.Convert(arm.position);

        Vec3 spidermanPos = Vec3.Convert(Spiderman.transform.position);

        if (Vec3.Distance(Vec3.Convert(transform.position), spidermanPos) <= distanceToCatch)
            finalPosition = spidermanPos;
        else if (Input.GetMouseButton(mouseButton))
            finalPosition = finalPosition + CustomQuaternion.Convert(transform.rotation).up * reachDistance;
            //finalPosition = finalPosition + Vec3.backward * reachDistance;

        float armBlend = armSpeed * Time.deltaTime;
        if (armBlend > 1f) armBlend = 1f;
        //Lerp
        arm.position = Vec3.Convert(currentPosition + (finalPosition - currentPosition) * armBlend);
    }

    Vec3 Move()
    {
        Vec3 dir = Vec3.zero;
        if (Input.GetKey(KeyCode.W)) 
            dir = dir + CustomQuaternion.Convert(this.transform.rotation).up;
        if (Input.GetKey(KeyCode.S)) 
            dir = dir + CustomQuaternion.Convert(this.transform.rotation).down;
        if (Input.GetKey(KeyCode.D)) 
            dir = dir + CustomQuaternion.Convert(this.transform.rotation).left ;
        if (Input.GetKey(KeyCode.A)) 
            dir = dir + CustomQuaternion.Convert(this.transform.rotation).right;
        dir.Normalize();
        transform.position = Vec3.Convert(Vec3.Convert(transform.position) + dir * (moveSpeed * Time.deltaTime));
        CollisionManager.instance.ResolveBoxCollision(this.GetComponent<AABB>());
        return dir;
    }

    void UpdateLegs(Vec3 dir)
    {
        Vec3 body = Vec3.Convert(transform.position);
        CustomQuaternion rotation = CustomQuaternion.Convert(transform.rotation);

        if (stepping == -1)
        {
            //Compruevo si alguna pata esta muy lejos de su posición idle nueva, si esta muy lejos la muevo hacia esa posición
            //float left = Vec3.Distance(planted[0], body + offsets[0]);
            //float right = Vec3.Distance(planted[1], body + offsets[1]);
            float left = Vec3.Distance(planted[0], body + Rotator.QuaternionRot(offsets[0], rotation));
            float right = Vec3.Distance(planted[1], body + Rotator.QuaternionRot(offsets[1], rotation));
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

            //Vec3 end = body + offsets[stepping] + dir * stepDistance;
            Vec3 end = body + Rotator.QuaternionRot(offsets[stepping], rotation) + dir * stepDistance;
            //Lerp
            planted[stepping] = stepStart + (end - stepStart) * stepProgress;
        }
        float height = stepHeight * stepProgress * (1f - stepProgress);

        for (int i = 0; i < 2; i++)
            feet[i].position = Vec3.Convert(i == stepping ? planted[i] + Vec3.up * height : planted[i]);

        if (stepProgress >= 1f) stepping = -1;
    }
}