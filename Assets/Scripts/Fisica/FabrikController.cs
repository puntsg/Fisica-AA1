using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class FabrikController : MonoBehaviour
{

    [Serializable]
    public class Arm
    {
        public List<Transform> joints;
        [NonSerialized]public List<Transform> acummulatedJoints;
        public List<Vec3> links => GetLinks();
        [NonSerialized] public List<float> lengths;
        public List<Vec3> acummulatedLinks => GetAcummulatedLinks();
        public List<Arm> subarms;
        public Transform target;
        public Vec3 targetPos;
        public float distance => GetDistance();

        float GetDistance()
        {
            return Vec3.Distance(Vec3.Convert(joints.LastOrDefault().position), GetTargetPos());
        }
        public Vec3 GetTargetPos()
        {
            if (target)
                return Vec3.Convert(target.position);
            else
                return targetPos;
        }
        List<Vec3> GetLinks()
        {
            List<Vec3> Links = new List<Vec3>();
            for (int i = 0; i < joints.Count - 1; i++)
                Links.Add(Vec3.Convert(joints[i + 1].position - joints[i].position));
            return Links;
        }
        List<Vec3> GetAcummulatedLinks()
        {
            List<Vec3> Links = new List<Vec3>();
            for (int i = 0; i < acummulatedJoints.Count - 1; i++)
                Links.Add(Vec3.Convert(acummulatedJoints[i + 1].position - acummulatedJoints[i].position));
            return Links;
        }
    }

    [SerializeField] public Arm arm;
    public List<float> distances;

    public float tolerance = 1.0f;
    public int maxIterations = 100000;
    public int countIterations = 0;

    private float lambda;
    private Vec3 initialPosition;

    private void Start()
    {
        initialPosition = Vec3.Convert(arm.joints[0].position);
        ExploreArm(arm, new List<Transform>());
    }
    void ExploreArm(Arm currentArm, List<Transform> previousJoints)
    {
        //longitudes fijas de cada hueso, solo una vez
        currentArm.lengths = new List<float>();
        for (int i = 0; i < currentArm.joints.Count - 1; i++)
            currentArm.lengths.Add(Vector3.Distance(currentArm.joints[i].position, currentArm.joints[i + 1].position));

        //si tiene previos, concatena la lista entera
        currentArm.acummulatedJoints = new List<Transform>();
        if (previousJoints.Count > 0)
            currentArm.acummulatedJoints = previousJoints;

        //añade los joints del braoz al acumulado
        foreach (Transform joint in currentArm.joints)
            currentArm.acummulatedJoints.Add(joint);

        foreach (Arm subArm in currentArm.subarms)
            ExploreArm(subArm, currentArm.acummulatedJoints);
    }
    bool GetDistanceTolerances()
    {
        foreach (float distance in distances)
            if (distance > tolerance)
                return false;
        return true;
    }
    bool AllLeavesReached(Arm currentArm)
    {
        if (currentArm.subarms.Count <= 0)
            return (currentArm.distance <= tolerance);
        else
        {
            foreach (Arm subArm in currentArm.subarms) {
                if (!AllLeavesReached(subArm))
                    return false;
            }
            return true;
        }
    }
    private void Update()
    {
        initialPosition = Vec3.Convert(arm.joints[0].position);
        List<Vec3> oldLinksPos = arm.links;
        countIterations = 0;
        while (countIterations < maxIterations && !AllLeavesReached(arm))
        {
            FirstStage(arm);
            SecondStage(arm, initialPosition);
            countIterations++;
        }
        RotateJoints(oldLinksPos);
    }
    void RotateJoints(List<Vec3> oldLinks)
    {
        for (int i = 0; i < arm.joints.Count; i++)
        {
            int link = Mathf.Min(i, oldLinks.Count - 1);
            Vec3 from = oldLinks[link].GetNormalizedVector();
            Vec3 to = arm.links[link].GetNormalizedVector();

            CustomQuaternion rotation = new CustomQuaternion(1 + Vec3.DotProduct(from, to), Vec3.Convert(from.CrossProduct(to))).Normalize();
            arm.joints[i].rotation = CustomQuaternion.Convert(CustomQuaternion.Multiply(rotation, CustomQuaternion.Convert(arm.joints[i].rotation)));
        }
    }
    void centroidArmSubBasePosition(Arm arm)
    {
        if(arm.subarms.Count > 0)
        {
            Vec3 subtarget = Vec3.zero;
            foreach (Arm subArm in arm.subarms)
                subtarget += Vec3.Convert(subArm.joints[0].position);
            arm.targetPos = subtarget/arm.subarms.Count;
        }
    }
    void FirstStage(Arm currentArm)
    {
        //for con forwards y centroid
        foreach (Arm subArm in currentArm.subarms)
            FirstStage(subArm);
        centroidArmSubBasePosition(currentArm);
        Forward(currentArm.joints, currentArm.GetTargetPos(), currentArm.lengths);
    }
    void SecondStage(Arm currentArm, Vec3 rootPos)
    {
        //for con backwards, cada rama empieza donde acaba su padre
        Backward(currentArm.joints, currentArm.lengths, rootPos);
        Vec3 subBasePos = Vec3.Convert(currentArm.joints[currentArm.joints.Count - 1].position);
        foreach (Arm subArm in currentArm.subarms)
            SecondStage(subArm, subBasePos);
    }
    
    void Forward(List<Transform> Joints, Vec3 target, List<float> lengths)
    {

        int numberOfJoints = Joints.Count;
        Joints[numberOfJoints - 1].position = Vec3.Convert(target);

        for (int i = numberOfJoints - 2; i >= 0; i--)
        {

            float linkSize = lengths[i];
            float denominator =
                Vec3.Distance(Vec3.Convert(Joints[i].position), Vec3.Convert(Joints[i + 1].position));

            lambda = linkSize / denominator;

            Joints[i].position = lambda * Joints[i].position + (1 - lambda) * Joints[i + 1].position;
        }
    }
    void Backward(List<Transform> Joints, List<float> lengths, Vec3 rootPosition)
    {

        int numberOfJoints = Joints.Count;
        Joints[0].position = Vec3.Convert(rootPosition);

        for (int i = 1; i < numberOfJoints; i++)
        {
            float linkSize = lengths[i - 1];
            float denominator = Vec3.Distance(Vec3.Convert(Joints[i - 1].position), Vec3.Convert(Joints[i].position));
            lambda = linkSize / denominator;
            Joints[i].position = lambda * Joints[i].position + (1 - lambda) * Joints[i - 1].position;
        }
    }
}
