using System.Collections.Generic;
using UnityEngine;

public class CCD : MonoBehaviour
{

    //public Transform Joint0;
    //public Transform Joint1;
    //public Transform Joint2;
    //public Transform endEffector;
    //
    public List<Transform> joints;
    public Transform endEffector => joints[joints.Count-1];

    //private int index = 2;
    //private Vector3[] JointsPos = new Vector3[3];
    //private Vector3[] Links = new Vector3[3];
    private int index = 0;
    private List<Vec3> JointsPos = new List<Vec3>();
    private List<Vec3> Links = new List<Vec3>();

    public Transform target;

    public float tolerance = 1.0f;
    public float maxIterations = 1e5f;
    private int countIterations = 0;
    private float distance;

    private float angleRotation;
    private Vec3 axisRotation;
    //Vec3[] referenceVectors = new Vec3[2];
    List<Vec3> referenceVectors;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        index = joints.Count - 2;
        //JointsPos[0] = Joint0.position;
        //JointsPos[1] = Joint1.position;
        //JointsPos[2] = Joint2.position;
        foreach (Transform joint in joints)
            JointsPos.Add(Vec3.Convert(joint.position));

        referenceVectors = new List<Vec3>(Links.Count - 2);

        GetLinks();

        //distance = Vector3.Magnitude(Links[2]);
        distance = Vec3.Magnitude(Links[Links.Count - 2]);
    }

    // Update is called once per frame
    void Update()
    {
        GetLinks();
        distance = Vec3.Distance(Vec3.Convert(endEffector.position), Vec3.Convert(target.position));
        if (countIterations < maxIterations && distance > tolerance)
        {
            //Vector3 currentJoint = JointsPos[index];
            Vec3 currentJoint = JointsPos[index];
            GetVectors(currentJoint);
            angleRotation = GetAngleRotation(referenceVectors);
            axisRotation = GetAxisRotation(referenceVectors);
            if (axisRotation.GetMagnitude() > 0)
            {
                //Quaternion rotation = Quaternion.AngleAxis(angleRotation * 180 / Mathf.PI, axisRotation);
                //CustomQuaternion rotation = CustomQuaternion.Angle(
                //    CustomQuaternion.FromEuler(angleRotation),
                //    CustomQuaternion.FromEuler(axisRotation)
                //);
                CustomQuaternion rotation = new CustomQuaternion(Mathf.Cos(angleRotation / 2), Vec3.Convert(axisRotation * Mathf.Sin(angleRotation / 2)));
                UpdatePosition(index, rotation);
            }
            if (index == 0)
                index = joints.Count - 2;
            else
                index--;

            countIterations++;
        }
        else
            countIterations = 0;
        
    }

    void GetLinks()
    {
        //for(int i = 0; i < 2; i++)
        //{
        //    Links[i] = JointsPos[i + 1] - JointsPos[i];
        // }
        //Links[2] = endEffector.position - JointsPos[2];
        JointsPos.Clear();
        foreach (Transform joint in joints)
            JointsPos.Add(Vec3.Convert(joint.position));

        Links.Clear();
        for (int i = 0; i < joints.Count - 1; i++)
            Links.Add(JointsPos[i + 1] - JointsPos[i]);
    }

    void GetVectors(Vec3 joint)
    {
        //referenceVectors[0] = Vec3.Normalize(endEffector.position - joint);
        //referenceVectors[1] = Vec3.Normalize(target.position - joint);
        referenceVectors = new List<Vec3>();
        referenceVectors.Add(Vec3.GetNormalizedVector(Vec3.Convert(endEffector.position) - joint));
        referenceVectors.Add(Vec3.GetNormalizedVector(Vec3.Convert(target.position) - joint));
    }
    float GetAngleRotation(List<Vec3> vectors)
    {
        float angle;
        angle = Mathf.Acos(Mathf.Clamp(Vec3.DotProduct(vectors[0], vectors[1]), -1.0f, 1.0f));
        return angle;
    }
    Vec3 GetAxisRotation(List<Vec3> vectors)
    {
        Vec3 axis = Vec3.CrossProduct(vectors[0], vectors[1]);
        axis.Normalize();
        return axis;
    }
    void UpdatePosition(int index, CustomQuaternion q)
    {

        /*f(index < 2)
            for(int i = index; i < 2; i++)
                JointsPos[i + 1] = JointsPos[i] + q * Links[i];
        */
        for (int i = index; i < Links.Count; i++)
            JointsPos[i + 1] = JointsPos[i] + q * Links[i];

        // endEffector.position = JointsPos[2] + q * Links[2];
        //Joint0.position = JointsPos[0];
        //Joint0.position = JointsPos[1];
        //Joint0.position = JointsPos[2];
        for (int i = index; i < joints.Count; i++)
        {
            joints[i].position = Vec3.Convert(JointsPos[i]);
            joints[i].rotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(q, CustomQuaternion.Convert(joints[i].rotation)));
        }
    }
}
