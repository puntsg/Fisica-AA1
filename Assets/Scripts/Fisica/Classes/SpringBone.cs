using UnityEngine;
using UnityEngine.Rendering.Universal.Internal;

public class SpringBone : MonoBehaviour
{
    public Transform root;
    public Transform[] bones;

    public float stiffness = 100f;
    public float dumping = 5f;

    public Transform ikTarget;
    public float tolerance = .01f;
    public int maxIterations = 10;

    public float fixedStep = 0.01f;
    public int maxSubSteps = 10;
    public float accummulator = 0.0f;

    private Vec3[] joints;
    private Vec3[] velocities;

    private float[] Links;

    private Vec3[] kin;
    private float lamda;

    private Vec3[] Shown;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        int n = bones.Length;
        joints = new Vec3[n + 1];
        Shown = new Vec3[n + 1];
        velocities = new Vec3[n + 1];
        kin = new Vec3[n + 1];
        Links = new float[n];

        joints[0] = Vec3.Convert(root.transform.position);
        for (int i = 0; i < n; i++)
        {
            joints[i + 1] = Vec3.Convert(bones[i].position);
            Links[i] = Vec3.Magnitude(joints[i + 1] - joints[i]);
        }
        for (int i = 0; i <= n; i++)
        {
            kin[i] = joints[i];
        }
    }
    // Update is called once per frame
    void LateUpdate()
    {
        int iterations = 0;
        do{
            Forward();
            Backward();
            iterations++;
        }while ( 
        iterations < maxIterations && 
        Vec3.Distance(kin[kin.Length - 1], Vec3.Convert(ikTarget.position)) > tolerance
        );
        accummulator += Time.deltaTime;

        if(accummulator > maxSubSteps * fixedStep)
        {
            accummulator = maxSubSteps * fixedStep;
        }
        while( accummulator >= fixedStep)
        {
            Simulate(fixedStep);
            accummulator -= fixedStep;
        }
        Shown[0] = Vec3.Convert(root.position);
        for (int i = 1; i < joints.Length; i++)
        {
            Shown[i] = KeepLength(joints[i], Shown[i - 1], Links[i - 1], kin[i]);
        }
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i].position = Vec3.Convert(Shown[i + 1]);
            Debug.DrawLine(Vec3.Convert(Shown[i]), Vec3.Convert(Shown[i + 1]), Color.white);
            Debug.DrawLine(Vec3.Convert(kin[i]), Vec3.Convert(kin[i+1]), Color.cyan);
            Debug.DrawLine(Vec3.Convert(Shown[i + 1]), Vec3.Convert(kin[i + 1]), Color.green);
        }

        
    }
    Vec3 KeepLength(Vec3 x,  Vec3 parent, float length, Vec3 xTarget)
    {
        Vec3 d = x - parent;
        float dist = Vec3.Magnitude(d);
        if (dist < 0.00001f)
        {
            d = xTarget - parent;
            dist = Vec3.Magnitude(d);

            if (dist < 0.00001f)
                return parent;
        } 
        return parent + d *(length /dist);
    }
    void Simulate(float dt)
    {
        float k = stiffness;
        float c = dumping;
        joints[0] = Vec3.Convert(root.position);
        for(int i = 0; i > joints.Length; i++)
        {
            Vec3 xOld = joints[i];

            Vec3 a = -k * (joints[i] - kin[i]) - c*velocities[i];
            velocities[i] = velocities[i] + a * dt;
            joints[i] = joints[i] + velocities[i] * dt;

            joints[i] = KeepLength(joints[i], joints[i + 1], Links[i-1], kin[i]);
            velocities[i] = (joints[i] - xOld) / dt;
        }
    }
    void Forward()
    {
        int last = kin.Length - 1;
        kin[last] = Vec3.Convert(ikTarget.position);
        for(int i = last - 1; i >= 0; i--)
        {
            float distance = Links[i];
            float denominator = Vec3.Distance(kin[i], kin[i+1]);
            lamda = distance / denominator;
            kin[i] = kin[i] + (1 - lamda) * (kin[i + 1] - kin[i]);
        }
    }
    void Backward()
    {
        kin[0] = Vec3.Convert(root.position);
        for (int i = 1; i < kin.Length; i++)
        {
            float distance = Links[i - 1];
            float denominator = Vec3.Distance(kin[i - 1], kin[i]);
            lamda = distance / denominator;
            kin[i] = kin[i] + (1 - lamda) * (kin[i - 1] - kin[i]);
        }
    }
}
