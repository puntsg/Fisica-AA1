using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class AdamGradient : MonoBehaviour
{
    [Header("Arm")]
    public List<Transform> joints;
    public Transform target;

    [Header("Params/Gradient")]
    public float alpha = 0.1f;
    [SerializeField]private float tolerance = 1f;
    [SerializeField]private float costFunction;

    [Header("Params/Adam")]
    // Parameters Adam's method - Adapt learning rate
    [SerializeField]private float beta1 = 0.9f;
    [SerializeField]private float beta2 = 0.999f;
    [SerializeField]private float epsilon = 1e-8f;
    [SerializeField]private int t = 1;
    [SerializeField]private Vec3 m_t = Vec3.zero;
    [SerializeField]private Vec3 v_t = Vec3.zero;

    [Header("Data")]
    [SerializeField]private List<float> ls;
    [SerializeField]private Vec3 gradient= Vec3.zero;
    [SerializeField]private Vec3 theta= Vec3.zero;
    [SerializeField]private List<Vec3> initialPositions;

    

    void Start()
    {
        //l1 = Vector3.Distance(Joint0.position, Joint1.position);
        //l2 = Vector3.Distance(Joint1.position, Joint2.position);
        //l3 = Vector3.Distance(Joint2.position, endEffector.position);
        initialPositions = new List<Vec3>();
        for (int i = 0; i < joints.Count; i++)
        {
            initialPositions.Add(Vec3.Convert(joints[i].position) - Vec3.Convert(joints[0].position));
            if ( i < joints.Count - 2)
                ls.Add(Vec3.Distance(Vec3.Convert(joints[i].transform.position), Vec3.Convert(joints[i+1].transform.position)));
        }

        costFunction = Vec3.Distance(GetEndEffectorPosition(theta), Vec3.Convert(target.position)) * Vec3.Distance(GetEndEffectorPosition(theta), Vec3.Convert(target.position));
        theta = Vec3.zero;
    }

    // Update is called once per frame
    void Update()
    {

        if (costFunction > tolerance)
        {
            t++;
            gradient = CalculateGradient();

            Vec3 newAlpha = AdaptativeLearningRate(gradient);
            theta += -newAlpha;
            //endEffector.position = GetEndEffectorPosition(theta);
            joints[joints.Count - 1].position = Vec3.Convert(GetEndEffectorPosition(theta));

            //Joint1.position = GetJoint1Position();
            //Joint2.position = GetJoint2Position();
            for (int i = 1; i < joints.Count; i++)
                joints[i].position = Vec3.Convert(GetJointPos(theta, i));
        }

        //costFunction = Vector3.Distance(endEffector.position, target.position) * Vector3.Distance(endEffector.position, target.position);
        costFunction = Vec3.Distance(GetEndEffectorPosition(theta), Vec3.Convert(target.position)) * Vec3.Distance(GetEndEffectorPosition(theta), Vec3.Convert(target.position));
    }


    Vec3 AdaptativeLearningRate(Vec3 gradient)
    {

        m_t = beta1 * m_t + (1 - beta1) * gradient;
        // v_t = beta2 * v_t + (1 - beta2) * Vector3.Scale(gradient, gradient);
        v_t = beta2 * v_t + (1 - beta2) * Vec3.Scale(gradient, gradient);

        //Vector3 m_hat = m_t / (1 - Mathf.Pow(beta1, t));
        //Vector3 v_hat = v_t / (1 - Mathf.Pow(beta2, t));
        Vec3 m_hat = m_t / (1 - Mathf.Pow(beta1, t));
        Vec3 v_hat = v_t / (1 - Mathf.Pow(beta2, t));

        /*Vector3 adaptiveAlpha = new Vector3(alpha * m_hat.x / Mathf.Sqrt(v_hat.x) + epsilon,
                                alpha * m_hat.y / Mathf.Sqrt(v_hat.y) + epsilon,
                                alpha * m_hat.z / Mathf.Sqrt(v_hat.z) + epsilon);
        */

        Vec3 adaptiveAlpha = new Vec3(alpha * m_hat.x / (Mathf.Sqrt(v_hat.x) + epsilon),
                              alpha * m_hat.y / (Mathf.Sqrt(v_hat.y) + epsilon),
                              alpha * m_hat.z / (Mathf.Sqrt(v_hat.z) + epsilon));

        return adaptiveAlpha;
    }


    float Cost(Vec3 theta)
    {
        Vec3 endEffector = GetEndEffectorPosition(theta);
        return Vec3.Distance(endEffector, Vec3.Convert(target.position)) * Vec3.Distance(endEffector, Vec3.Convert(target.position));

    }

    Vec3 CalculateGradient()
    {

        Vec3 gradientVector;

        float step = 0.0001f;

        Vec3 thetaXPlus = new Vec3(theta.x + step, theta.y, theta.z);
        Vec3 thetaYPlus = new Vec3(theta.x, theta.y + step, theta.z);
        Vec3 thetaZPlus = new Vec3(theta.x, theta.y, theta.z + step);

        float DCostDX = (Cost(thetaXPlus) - Cost(theta)) / step;
        float DCostDY = (Cost(thetaYPlus) - Cost(theta)) / step;
        float DCostDZ = (Cost(thetaZPlus) - Cost(theta)) / step;


        gradientVector = new Vec3(DCostDX, DCostDY, DCostDZ);
        return gradientVector;
    }


 
    Vec3 GetEndEffectorPosition(Vec3 theta) => GetJointPos(theta, joints.Count  - 1);
    Vec3 GetJointPos(Vec3 theta, int jointIndex)
    {
        //Al igual que el FK, va aplicando en base a la rotación inicial
        List<Vec3> points = new List<Vec3>();
        for (int i = 0; i < initialPositions.Count; i++)
            points.Add(Vec3.Convert(joints[0].position) + initialPositions[i]);

        float[] angles = { theta.x, theta.y, theta.z };

        //Siguientes tres lineas: corrección IA para rotar en los tres ejes correctamente
        int[] angleJoints = { 0, 0, 4 };                                  
        Vector3[] angleAxes = { Vector3.up, Vector3.right, Vector3.right };  

        for (int j = angles.Length - 1; j >= 0; j--)    
        {
            //Se mantiene como en el brazo de la AA1
            Vec3 pivot = points[angleJoints[j]];
            for (int k = angleJoints[j] + 1; k <= jointIndex; k++)
            {
                Vec3 pseudoLink = points[k] - pivot;
                points[k] = pivot + Vec3.Convert(Rotator.QuaternionRot(Vec3.Convert(pseudoLink), angles[j], angleAxes[j]));
            }
        }
        return points[jointIndex];
    }
}
