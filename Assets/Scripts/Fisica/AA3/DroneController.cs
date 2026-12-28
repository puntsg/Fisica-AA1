using UnityEngine;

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
        RotateDrone();
        MoveDrone();
        MoveHelix();
    }
    void RotateDrone()
    {
        //Mismo codigo que Otto
        Vector2 mouseInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        float angle = mouseInput.x * Time.deltaTime;
        CustomQuaternion turn = CustomQuaternion.FromEuler(Vec3.up * angle);
        transform.rotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(turn, CustomQuaternion.Convert(transform.rotation)));

        //Rotación de la camara
        cameraAngle += mouseInput.y * cameraSpeed* Time.deltaTime;
        cameraAngle = Mathf.Clamp(cameraAngle, minCameraAngle, maxCameraAngle);
        Camera.transform.localRotation = CustomQuaternion.Convert(CustomQuaternion.FromEuler(new Vec3(cameraAngle, 0, 0) * Mathf.PI / 180f));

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
}
