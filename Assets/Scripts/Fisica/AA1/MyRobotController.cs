using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MyRobotController : MonoBehaviour
{
    [Header("Inputs")]
    [SerializeField] public Vector2 moveInput = Vector2.zero;
    [SerializeField]public Vector2 mouseInput = Vector2.zero;
    [SerializeField] public float mouseWheelInput = 0;
    [SerializeField] public bool mousePressed = false;

    [Header("ObjectReferences")]
    [SerializeField] GameObject body;
    [SerializeField] List<GameObject> armSegments;
    [SerializeField] GameObject shovel;
    [Header("ObjectReferences/Data")]
    [SerializeField] List<Transform> jointsTransform = new List<Transform>();
    [SerializeField] List<Joint> jointData = new List<Joint>();
    [SerializeField] Transform shovelTransform;
    [SerializeField] Joint shovelJoint;
    [SerializeField] Transform bodyTransform;
    [SerializeField] Joint bodyJoint;
    [SerializeField] List<float> angles = new List<float>();

    [Header("Movement")]
    [SerializeField] float currentSpeed = 0;
    [SerializeField] float acceleration = 2;
    [SerializeField] float maxSpeed = 5;
    [Header("Movemet/Turn")]
    [SerializeField] float currentTurnSpeed = 0;
    [SerializeField] float turnAcceleration = 45;
    [SerializeField] float maxTurnSpeed = 90;

    [Header("Rotation")]
    [SerializeField] float rotationSpeed = 2.0f;
    [Header("Rotation/Body")]
    [SerializeField] float bodyRotation = 0;
    [Header("Rotation/Arm")]
    [SerializeField] int selectedArmJoint = 0;
    [SerializeField] float armRotationX = 0;
    [SerializeField] float armRotationZ = 0;
    [Header("Rotation/Shovel")]
    [SerializeField] float shovelRotation = 0;
    [SerializeField] float shovelSpeed = 0.1f;

    [Header("StateVars")]
    [SerializeField] bool bodyRotationEnabled = true;
    [SerializeField] bool shovelRotationEnabled = true;
    [SerializeField] bool armRotationEnabled = true;

    Vector3[] initPos;
    CustomQuaternion[] initRot;
    public Rigidbody rb;

    enum ControlMode
    {
        Body,
        ArmX,
        ArmZ
    }

    ControlMode currentMode;
    private void Start()
    {
        //Configuramos las listas
        bodyTransform = body.transform;
        jointsTransform.Add(bodyTransform);
        foreach (GameObject segment in armSegments)
            jointsTransform.Add(segment.transform);
        shovelTransform = shovel.transform;
        jointsTransform.Add(shovelTransform);
        
        bodyJoint = bodyTransform.GetComponent<Joint>();
        foreach(Transform joint in jointsTransform){
            jointData.Add(joint.GetComponent<Joint>());
            angles.Add(0);
        }
        shovelJoint = shovelTransform.GetComponent<Joint>();


        //Esto es para que el retón no escape de la pantalla, ni caso
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        initPos = new Vector3[jointsTransform.Count];
        initRot = new CustomQuaternion[jointsTransform.Count];
        for(int i = 0; i < jointsTransform.Count; i++)
        {
            CustomQuaternion root = ToCustomQuaternion(transform.rotation);
            initPos[i] = Rotator.QuaternionRot(jointsTransform[i].position - transform.position, root);
            initRot[i] = CustomQuaternion.Multiply(root, ToCustomQuaternion(jointsTransform[i].rotation));
        }

        rb = GetComponent<Rigidbody>();

        currentMode = ControlMode.Body;
    }

    static CustomQuaternion ToCustomQuaternion(Quaternion q)
    {
        return new CustomQuaternion(q.w, q.x, q.y, q.z);
    }

    static Quaternion ToQuaternion(CustomQuaternion q)
    {
        return new Quaternion(q.x, q.y, q.z, q.w);
    }
    void CheckInputs()
    {
        moveInput = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        mouseInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        mouseWheelInput = Input.mouseScrollDelta.y;
        mousePressed = Input.GetMouseButton(0);
    }

    private void Update()
    {
        CheckInputs();
    }

    private void FixedUpdate()
    {
        Move();
        //Rodrigo, en un inicio nos estabamos ayudando de esta web https://www.alanzucconi.com/2017/04/06/forward-kinematics/ , pero no cuadraba con lo del FK
        //P = punto
        //D = distancia
        //a = angulo
        //Para el primero --> P1 = P0 + D1
        //La formula queda en, Pi = Pi-1 + rotacion(Di, Pi-1, a0)
        //donde a0 va la acumulación de rotaciones anteriores
        //El for ya viene dentro del applyFK
        if(!mousePressed && bodyRotationEnabled)
            MoveBody();
        if (mousePressed && armRotationEnabled)
            MoveArm();
        if (mouseWheelInput != 0 && shovelRotationEnabled)
            MoveShovel();
        if(Input.GetKeyDown(KeyCode.R) && (shovelRotationEnabled && armRotationEnabled && bodyRotationEnabled))
            RestoreRotations();
        if(Input.GetKeyDown(KeyCode.Alpha1))
            currentMode = ControlMode.Body;
        if (Input.GetKeyDown(KeyCode.Alpha2))
            currentMode = ControlMode.ArmX;
        if(Input.GetKeyDown(KeyCode.Alpha3))
            currentMode = ControlMode.ArmZ;

        Debug.Log(currentMode);
    }
    private void Move()
    {
        //Movimiento to' suave
        if(moveInput.y != 0)
            currentSpeed += -moveInput.y * acceleration * Time.fixedDeltaTime;
        else
        {
            if (currentSpeed > 0)
                currentSpeed = Mathf.Clamp(currentSpeed - (acceleration*2) * Time.fixedDeltaTime, 0, maxSpeed);
            else if(currentSpeed < 0)
                currentSpeed = Mathf.Clamp(currentSpeed + (acceleration * 2) * Time.fixedDeltaTime, -maxSpeed, 0);
        }
        currentSpeed = Mathf.Clamp(currentSpeed, -maxSpeed, maxSpeed);
        //transform.Translate(Vector3.forward * currentSpeed * Time.deltaTime);
        rb.MovePosition(rb.position + rb.rotation * Vector3.forward * currentSpeed * Time.fixedDeltaTime);
        //Rotación to' suave chaval
        if (moveInput.x != 0)
            currentTurnSpeed += moveInput.x * turnAcceleration * Time.fixedDeltaTime;
        else
        {
            if (currentTurnSpeed > 0)
                currentTurnSpeed = Mathf.Clamp(currentTurnSpeed - (turnAcceleration * 4) * Time.fixedDeltaTime, 0, maxTurnSpeed);
            else if (currentTurnSpeed < 0)
                currentTurnSpeed = Mathf.Clamp(currentTurnSpeed + (turnAcceleration * 4) * Time.fixedDeltaTime, -maxTurnSpeed, 0);
        }
        currentTurnSpeed = Mathf.Clamp(currentTurnSpeed, -maxTurnSpeed, maxTurnSpeed);
        //transform.Rotate(Vector3.up * currentTurnSpeed * Time.deltaTime);
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0, currentTurnSpeed * Time.fixedDeltaTime, 0));
    }
    void RestoreRotations()
    {
        bodyRotationEnabled = armRotationEnabled = shovelRotationEnabled = false;

        Vector3[] startPos = new Vector3[jointsTransform.Count];
        CustomQuaternion[] startRot = new CustomQuaternion[jointsTransform.Count];
        CustomQuaternion rootConjugate = ToCustomQuaternion(transform.rotation).GetConjugatedQuaternion();
        for(int i = 0; i < jointsTransform.Count; i++)
        {
            startPos[i] = Rotator.QuaternionRot(jointsTransform[i].position - transform.position, rootConjugate);
            startRot[i] = CustomQuaternion.Multiply(rootConjugate, ToCustomQuaternion(jointsTransform[i].rotation));
        }

        LeanTween.value(0f, 1f, 2f).setOnUpdate(delegate (float r)
        {
            CustomQuaternion root = ToCustomQuaternion(transform.rotation);
            for (int i = 0; i < jointsTransform.Count; i++)
            {
                Vector3 pos = CustomLerps.Lerp(startPos[i], initPos[i], r);
                CustomQuaternion rot = CustomLerps.SLERP(startRot[i], initRot[i], r);

                jointsTransform[i].position = transform.position + Rotator.QuaternionRot(pos, root);
                jointsTransform[i].rotation = ToQuaternion(CustomQuaternion.Multiply(root, rot));
            }

        }).setOnComplete(delegate ()
        {
            bodyRotation = armRotationX = armRotationZ = shovelRotation = 0f;
            bodyRotationEnabled = armRotationEnabled = shovelRotationEnabled = true;

        });

        //armRotationEnabled = false;
        //LeanTween.value(armRotationX,0,2).setOnUpdate(delegate(float r){
        //    float delta = r - armRotationX;
        //    Vector3 axis = bodyTransform.right;
        //    for (int i = 0; i < armSegments.Count; i++)
        //        FK.ApplyFK(jointsTransform, axis, delta, true, i+1);
        //    armRotationX = r;

        //}).setOnComplete(delegate (){
        //    armRotationEnabled=true;
        //});

        //LeanTween.value(armRotationZ, 0, 2).setOnUpdate(delegate (float r) {
        //    float delta = r - armRotationZ ;
        //    Vector3 axis = bodyTransform.forward;
        //    for (int i = 0; i < armSegments.Count; i++)
        //        FK.ApplyFK(jointsTransform, axis, delta, true, i+1);
        //    armRotationZ = r;
        //});

        //shovelRotationEnabled = false;
        //LeanTween.value(shovelRotation, 0, 2).setOnUpdate(delegate (float r) {
        //    float delta = r - shovelRotation;
        //    FK.ApplyFK(jointsTransform, jointsTransform[jointsTransform.Count - 1].right, delta, true, jointsTransform.Count - 1);
        //    shovelRotation = r;

        //}).setOnComplete(delegate () {
        //    shovelRotationEnabled = true;
        //});

        //bodyRotationEnabled = false;
        //LeanTween.value(bodyRotation, 0, 2).setOnUpdate(delegate (float r) {
        //    float delta = r - bodyRotation;
        //    FK.ApplyFK(jointsTransform, transform.up, delta, true, 0);
        //    bodyRotation = r;

        //}).setOnComplete(delegate () {

        //    CustomQuaternion root = ToCustomQuaternion(transform.rotation);
        //    for(int i = 0; i < jointsTransform.Count; i++)
        //    {
        //        jointsTransform[i].position = transform.position + Rotator.QuaternionRot(initPos[i], root);
        //        jointsTransform[i].rotation = ToQuaternion(CustomQuaternion.Multiply(root, initRot[i]));
        //    }

        //    bodyRotationEnabled = true;
        //});
    }
    void MoveArm()
    {
        Joint baseJoint = jointData[1];
        float factorX = currentMode == ControlMode.Body || currentMode == ControlMode.ArmX ? 1f : 0f;
        float factorZ = currentMode == ControlMode.Body || currentMode == ControlMode.ArmZ ? 1f : 0f;
        float newArmAngleX = armRotationX + mouseInput.y * rotationSpeed * factorX;
        newArmAngleX = Mathf.Clamp(newArmAngleX, baseJoint.MinAngle, baseJoint.MaxAngle);
        float deltaX = newArmAngleX - armRotationX;
        float newArmAngleZ = armRotationZ + mouseInput.x * rotationSpeed * factorZ;
        newArmAngleZ = Mathf.Clamp(newArmAngleZ, baseJoint.MinAngle, baseJoint.MaxAngle);
        float deltaZ = newArmAngleZ - armRotationZ;
        for (int i = 0; i < armSegments.Count; i++)
        {
            FK.ApplyFK(jointsTransform, bodyTransform.right, deltaX, true, i+1);
            FK.ApplyFK(jointsTransform, bodyTransform.forward, deltaZ, true, i+1);
        }
        armRotationX = newArmAngleX;
        armRotationZ = newArmAngleZ;
    }
    void MoveShovel()
    {
        float newShovel = shovelRotation + mouseWheelInput * shovelSpeed;
        newShovel = Mathf.Clamp(newShovel, shovelJoint.MinAngle, shovelJoint.MaxAngle);
        float delta = newShovel - shovelRotation;
        FK.ApplyFK(jointsTransform, jointsTransform[jointsTransform.Count-1].right, delta, true, jointsTransform.Count - 1);
        shovelRotation = newShovel;
    }
    void MoveBody()
    {
        float newBody = bodyRotation + mouseInput.x * rotationSpeed;
        newBody %= (2 * Mathf.PI);
        float delta = newBody - bodyRotation;
        FK.ApplyFK(jointsTransform, transform.up, delta, true, 0);
        bodyRotation = newBody;
    }
}
