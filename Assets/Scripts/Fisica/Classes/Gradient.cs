using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class AdamGradient : MonoBehaviour
{
    public List<Transform> joints;
    public Transform target;

    public float alpha = 0.1f;
    private float tolerance = 1f;
    private float costFunction;

    private Vec3 basePos => Vec3.Convert(joints[0].position);
    private List<float> ls;
    private List<float> gradient;
    private List<float> theta;

    // Parameters Adam's method - Adapt learning rate
    private float beta1 = 0.9f;
    private float beta2 = 0.999f;
    private float epsilon = 1e-8f;
    private int t = 1;
    private List<float> m_t;
    private List<float> v_t;






    // Start is called before the first frame update
    void Start()
    {

        //Adaptar el codigo en clase pero escalable a multiples brazos, primero se calcula la distancia ent re las articulaciones
        ls = new List<float>();
        theta = new List<float>();
        m_t = new List<float>();
        v_t = new List<float>();

        for (int i = 0; i < joints.Count - 1; i++)
        {
            ls.Add(Vec3.Distance(Vec3.Convert(joints[i].position), Vec3.Convert(joints[i + 1].position)));
            theta.Add(0);
            m_t.Add(0);
            v_t.Add(0);
        }
        costFunction = Cost(theta);
    }

    // Update is called once per frame
    void Update()
    {
        if (costFunction > tolerance)
        {
            t++;
            gradient = CalculateGradient();
            List<float> newAlpha = AdaptativeLearningRate(gradient);
            for (int k = 0; k < theta.Count; k++)
                theta[k] -= newAlpha[k];

            for (int i = 1; i < joints.Count; i++)       
                joints[i].position = Vec3.Convert(GetJointPosition(theta, i));
        }
        costFunction = Cost(theta);
    }


    List<float> AdaptativeLearningRate(List<float> gradient)
    {
        List<float> adaptiveAlpha = new List<float>();
        for (int k = 0; k < gradient.Count; k++)
        {
            m_t[k] = beta1 * m_t[k] + (1 - beta1) * gradient[k];
            v_t[k] = beta2 * v_t[k] + (1 - beta2) * gradient[k] * gradient[k];
            float m_hat = m_t[k] / (1 - Mathf.Pow(beta1, t));
            float v_hat = v_t[k] / (1 - Mathf.Pow(beta2, t));
            adaptiveAlpha.Add(alpha * m_hat / (Mathf.Sqrt(v_hat) + epsilon));
        }
        return adaptiveAlpha;
    }

    float Cost(List<float> theta)
    {
        float d = Vec3.Distance(GetEndEffectorPosition(theta), Vec3.Convert(target.position));
        return d * d;
    }

    List<float> CalculateGradient()
    {
        List<float> gradientVector = new List<float>();
        float step = 0.0001f;
        float baseCost = Cost(theta);             

        for (int k = 0; k < theta.Count; k++)
        {
            List<float> thetaPlus = new List<float>(theta); 
            thetaPlus[k] += step;                             
            gradientVector.Add((Cost(thetaPlus) - baseCost) / step);
        }
        return gradientVector;
    }


    Vec3 GetEndEffectorPosition(List<float> theta) => GetJointPosition(theta, joints.Count - 1);

    Vec3 GetJointPosition(List<float> theta, int index)
    {
        Vec3 position = basePos;
        float angle = 0;
        for (int i = 0; i < index; i++)
        {
            angle += theta[i];  
            position = position + new Vec3(ls[i] * Mathf.Cos(angle), ls[i] * Mathf.Sin(angle), 0);
        }
        return position;
    }
}
