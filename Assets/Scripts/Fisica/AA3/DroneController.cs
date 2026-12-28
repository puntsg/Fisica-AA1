using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class DroneController : MonoBehaviour
{
    [Header("Speed Params")]
    float speed = 0;
    Vec3 currentVelocity = Vec3.zero;
    [SerializeField] float acceleration = 2;
    [SerializeField] float maxSpeed = 5;

    [Header("Camera")]
    [SerializeField] GameObject Camera;
    float cameraSpeed = 90;
    float cameraAngle = 0f;
    float minCameraAngle = -10, maxCameraAngle = 10;

    [Header("Animation")]
    public GameObject[] clockwiseHelix;
    public GameObject[] nonClockwiseHelix;

    [Header("collisions")]
    public AABB[] collisions;

    [Header("Targets")]
    public float targetDisplacementSpeed = .5f;
    public GameObject leftTarget;
    public Vec3 minLeftBounds = -Vec3.one;
    public Vec3 maxLeftBounds = Vec3.one;
    public GameObject rightTarget;
    public Vec3 minRightBounds = -Vec3.one;
    public Vec3 maxRightBounds = Vec3.one;

    [Header("control")]
    bool canRotate = false;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Esto es para que el retón no escape de la pantalla, ni caso
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        collisions = GetComponentsInChildren<AABB>();
    }

    // Update is called once per frame
    void Update()
    {
        MoveArmTargets();
        RotateDrone();
        MoveDrone();
        MoveHelix();
    }
    void RotateDrone()
    {
        if (canRotate)
        {
            //Mismo codigo que Otto
            Vector2 mouseInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            float angle = mouseInput.x * Time.deltaTime;
            CustomQuaternion turn = CustomQuaternion.FromEuler(Vec3.up * angle);
            transform.rotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(turn, CustomQuaternion.Convert(transform.rotation)));

            //Rotación de la camara
            cameraAngle += mouseInput.y * cameraSpeed * Time.deltaTime;
            cameraAngle = Mathf.Clamp(cameraAngle, minCameraAngle, maxCameraAngle);
            Camera.transform.localRotation = CustomQuaternion.Convert(CustomQuaternion.FromEuler(new Vec3(cameraAngle, 0, 0) * Mathf.PI / 180f));
        }
    }
    void MoveDrone()
    {
        Vec3 inputDir = Vec3.zero;

        //Inputs
        if (Input.GetKey(KeyCode.W))
            inputDir.z = 1;
        else if (Input.GetKey(KeyCode.S))
            inputDir.z = -1;

        if (Input.GetKey(KeyCode.Q))
            inputDir.y = -1;
        else if (Input.GetKey(KeyCode.E))
            inputDir.y = 1;

        if (Input.GetKey(KeyCode.A))
            inputDir.x = -1;
        else if (Input.GetKey(KeyCode.D))
            inputDir.x = 1;

        //Debug.Log("Move Input:" + inputDir.x + ", " + inputDir.y + ", " + inputDir.z);
        //obtener posición y rotación
        Vec3 pos = Vec3.Convert(transform.position);
        CustomQuaternion rot = CustomQuaternion.Convert(transform.rotation);

        //Calcular la fuerza de movimiento, adaptado del MyRobotConreoller de la AA1
        //X
        if (inputDir.x != 0)
            currentVelocity.x += inputDir.x * acceleration * Time.deltaTime;
        else
        {
            if (currentVelocity.x > 0)
                currentVelocity.x = Mathf.Clamp(currentVelocity.x - (acceleration * 2) * Time.deltaTime, 0, maxSpeed);
            else if (currentVelocity.x < 0)
                currentVelocity.x = Mathf.Clamp(currentVelocity.x + (acceleration * 2) * Time.deltaTime, -maxSpeed, 0);
        }
        //Y
        if (inputDir.y != 0)
            currentVelocity.y += inputDir.y * acceleration * Time.deltaTime;
        else
        {
            if (currentVelocity.y > 0)
                currentVelocity.y = Mathf.Clamp(currentVelocity.y - (acceleration * 2) * Time.deltaTime, 0, maxSpeed);
            else if (currentVelocity.y < 0)
                currentVelocity.y = Mathf.Clamp(currentVelocity.y + (acceleration * 2) * Time.deltaTime, -maxSpeed, 0);
        }
        //Z
        if (inputDir.z != 0)
            currentVelocity.z += inputDir.z * acceleration * Time.deltaTime;
        else
        {
            if (currentVelocity.z > 0)
                currentVelocity.z = Mathf.Clamp(currentVelocity.z - (acceleration * 2) * Time.deltaTime, 0, maxSpeed);
            else if (currentVelocity.z < 0)
                currentVelocity.z = Mathf.Clamp(currentVelocity.z + (acceleration * 2) * Time.deltaTime, -maxSpeed, 0);
        }

        //si excede la vel maxima, la fija
        if (currentVelocity.GetMagnitude() > maxSpeed)
            currentVelocity = currentVelocity.GetNormalizedVector() * maxSpeed;

        //pasar la velocidad a los ejes del dron
        Vec3 moveDir = rot.right * currentVelocity.x + rot.up * currentVelocity.y + rot.forward * currentVelocity.z;

        //fija nueva pos final
        pos = pos + moveDir * Time.deltaTime;
        transform.position = Vec3.Convert(pos);

        //Repasa colisión
        foreach (AABB collision in collisions)
            moveDir = CollisionManager.instance.ResolveCollision(collision, transform, moveDir);

        //Nueva velocidad para salir de la colisión
        currentVelocity = new Vec3(Vec3.DotProduct(moveDir, rot.right), Vec3.DotProduct(moveDir, rot.up), Vec3.DotProduct(moveDir, rot.forward));

    }
    void MoveHelix()
    {
        foreach (GameObject go in clockwiseHelix)
        {
            CustomQuaternion turn = CustomQuaternion.FromEuler(Vec3.up * 180 * Time.deltaTime);
            go.transform.localRotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(CustomQuaternion.Convert(go.transform.localRotation), turn));
        }
        foreach (GameObject go in nonClockwiseHelix)
        {
            CustomQuaternion turn = CustomQuaternion.FromEuler(Vec3.up * -180 * Time.deltaTime);
            go.transform.localRotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(CustomQuaternion.Convert(go.transform.localRotation), turn));
        }
    }

    void MoveArmTargets()
    {
        bool movingLeft = Input.GetMouseButton(0);
        bool movingRight = Input.GetMouseButton(1);
        if(movingLeft || movingRight)
            canRotate = false;
        else
            canRotate = true;
        
        if (movingLeft)
        {
            Vec3 mouseInput = new Vec3(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"), Input.mouseScrollDelta.y * 10);
            Vec3 targetPos = Vec3.Convert(leftTarget.transform.localPosition) + mouseInput * targetDisplacementSpeed * Time.deltaTime;
            targetPos.x = Mathf.Clamp(targetPos.x, minLeftBounds.x, maxLeftBounds.x);
            targetPos.y = Mathf.Clamp(targetPos.y, minLeftBounds.y, maxLeftBounds.y);
            targetPos.z = Mathf.Clamp(targetPos.z, minLeftBounds.z, maxLeftBounds.z);
            leftTarget.transform.localPosition = Vec3.Convert(targetPos);
        }
        if (movingRight)
        {
            Vec3 mouseInput = new Vec3(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"), Input.mouseScrollDelta.y * 10);
            Vec3 targetPos = Vec3.Convert(rightTarget.transform.localPosition) + mouseInput * targetDisplacementSpeed * Time.deltaTime;
            targetPos.x = Mathf.Clamp(targetPos.x, minRightBounds.x, maxLeftBounds.x);
            targetPos.y = Mathf.Clamp(targetPos.y, minRightBounds.y, maxLeftBounds.y);
            targetPos.z = Mathf.Clamp(targetPos.z, minRightBounds.z, maxLeftBounds.z);
            rightTarget.transform.localPosition = Vec3.Convert(targetPos);
        }
    }
}
