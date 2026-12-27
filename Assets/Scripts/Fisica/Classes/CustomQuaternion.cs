using System;
using Unity.VisualScripting;
using UnityEngine;

public class CustomQuaternion
{
    public float w, x, y, z;
    public static CustomQuaternion Convert(Quaternion quaternionToConvert) { 
        return new CustomQuaternion(quaternionToConvert.w, quaternionToConvert.x, quaternionToConvert.y, quaternionToConvert.z); 
    }
    public static Quaternion Convert(CustomQuaternion quaternionToConvert) { 
        return new Quaternion(quaternionToConvert.x, quaternionToConvert.y, quaternionToConvert.z, quaternionToConvert.w); 
    }
    public CustomQuaternion(float new_w, float new_x, float new_y, float new_z)
    {   
        w = new_w;
        x = new_x;
        y = new_y;
        z = new_z;
    }
    public CustomQuaternion(Vector3 p)
    {
        w = 0;
        x = p.x;
        y = p.y;
        z = p.z;
    }
    public CustomQuaternion(float mag, Vector3 p)
    {
        w = mag;
        x = p.x;
        y = p.y;
        z = p.z;
    }
    public float GetQuatNorm()
    {
        return (float)Mathf.Sqrt(w * w + x * x + y * y + z * z);
        //        return ((w * w) + (x * x) + (y * y) + (z * z));
    }
    public CustomQuaternion GetConjugatedQuaternion()
    {
        return new CustomQuaternion(w, -x, -y, -z);
    }
    public CustomQuaternion Normalize()
    {
        float norm = GetQuatNorm();
        if (norm < 1e-8f)
            throw new InvalidOperationException("Cannot normalize a zero quaternion");
        return new CustomQuaternion(
            w / norm,
            x / norm,
            y / norm,
            z / norm
         );
    }
    public CustomQuaternion GetInversedQuaternion() => GetInversedQuaternion(this);
    public static CustomQuaternion GetInversedQuaternion(CustomQuaternion q)
    {
        float norm = q.GetQuatNorm();
        return new CustomQuaternion(
            q.w/norm, 
            -q.x/norm, 
            -q.y/norm,
            -q.z/norm
         );
    }
    public static CustomQuaternion Multiply(CustomQuaternion a, CustomQuaternion b)
    {
        return new CustomQuaternion(
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z,
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w
         );
    }
    public static CustomQuaternion Multiply(CustomQuaternion a, float b)
    {
        return new CustomQuaternion(a.w * b, a.x * b, a.y * b, a.z * b);
    }
    public static CustomQuaternion Sum(CustomQuaternion a, CustomQuaternion b)
    {
        return new CustomQuaternion(a.w + b.w, a.x + b.x, a.y + b.y, a.z + b.z);
    }
    public static float Angle(CustomQuaternion a, CustomQuaternion b)
    {
        float p = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        float absP = Math.Abs(p);
        float clamP = Math.Min(absP, 1.0f);
        float rad = MathF.Acos(clamP) * 2.0f;
        return rad * (180.0f / MathF.PI);
    }
    public Vec3 ToEuler() => ToEuler(this);
    public static Vec3 ToEuler(CustomQuaternion q)
    {
        //formula sacada de wikipedia: https://en.wikipedia.org/wiki/Conversion_between_quaternions_and_Euler_angles#Quaternion_to_angles_(in_ZYX_sequence)_conversion
        return new Vec3(
            //pitch θ X
            Mathf.Asin(2 * (q.w * q.x - q.y * q.z)),
            //yaw ψ  Y
            Mathf.Atan2(2 * (q.x * q.z + q.w * q.y), 1 - 2 * ((q.x * q.x) + (q.y * q.y))),
            //roll ϕ  Z
            Mathf.Atan2(2 * (q.x * q.y + q.w *q. z), 1 - 2 * ((q.x * q.x) + (q.z * q.z)))
         ); 
    }

    public static CustomQuaternion FromEuler(Vec3 eulerAngles)
    {
        //formula sacada de wikipedia: https://en.wikipedia.org/wiki/Conversion_between_quaternions_and_Euler_angles#Angles_(in_ZYX_sequence)_to_quaternion_conversion
        float cx = Mathf.Cos(eulerAngles.x / 2);
        float sx = Mathf.Sin(eulerAngles.x/2);

        float cy = Mathf.Cos(eulerAngles.y / 2);
        float sy = Mathf.Sin(eulerAngles.y / 2);

        float cz = Mathf.Cos(eulerAngles.z / 2);
        float sz = Mathf.Sin(eulerAngles.z / 2);
        return new CustomQuaternion(
            //Magnitude W
            cx * cy * cz + sx * sy * sz,
            //pitch θ X
            sx * cy * cz + cx * sy * sz,
            //yaw ψ  Y
            cx * sy * cz - sx * cy * sz,
            //roll ϕ  Z
            cx * cy * sz - sx * sy * cz
         );
    }
    //Fwd, bwd
    public Vec3 forward => GetForwardVector(this);
    public static Vec3 GetForwardVector(CustomQuaternion q)
    {

        //Corrección IA para evitar Grimbal y NaN
        if (Mathf.Abs(2 * (q.w * q.x - q.y * q.z)) > 0.9999f)
            return Rotator.QuaternionRot(Vec3.forward, q);

        //esto ya es codigo basado en la web
        Vec3 eulerRot = q.ToEuler();
        return new Vec3(
            Mathf.Cos(eulerRot.x) * Mathf.Sin(eulerRot.y),
            -Mathf.Sin(eulerRot.x),
            Mathf.Cos(eulerRot.x) * Mathf.Cos(eulerRot.y)
        );
    }
    public Vec3 backward => GetBackwardVector(this);
    public static Vec3 GetBackwardVector(CustomQuaternion q)
    {
        Vec3 forwardVec = GetForwardVector(q);
        return new Vec3(
            -forwardVec.x,
            -forwardVec.y,
            -forwardVec.z
        );
    }

    //Right/Left
    public Vec3 right => GetRightVector(this);
    public static Vec3 GetRightVector(CustomQuaternion q)
    {
        //Corrección IA para evitar Grimbal y NaN
        if (Mathf.Abs(2 * (q.w * q.x - q.y * q.z)) > 0.9999f)
            return Rotator.QuaternionRot(Vec3.right, q);

        //esto ya es codigo basado en la web
        Vec3 eulerRot = q.ToEuler();
        return new Vec3(
            Mathf.Cos(eulerRot.y) * Mathf.Cos(eulerRot.z) + Mathf.Sin(eulerRot.y) * Mathf.Sin(eulerRot.x) * Mathf.Sin(eulerRot.z),
            Mathf.Cos(eulerRot.x) * Mathf.Sin(eulerRot.z),
            -Mathf.Sin(eulerRot.y) * Mathf.Cos(eulerRot.z) + Mathf.Cos(eulerRot.y) * Mathf.Sin(eulerRot.x) * Mathf.Sin(eulerRot.z)
        );
    }
    public Vec3 left => GetLeftVector(this);
    public static Vec3 GetLeftVector(CustomQuaternion q)
    {
        Vec3 rightVec = GetRightVector(q);
        return new Vec3(
            -rightVec.x,
            -rightVec.y,
            -rightVec.z
        );
    }

    //Up Down
    public Vec3 up => GetUpVector(this);
    public static Vec3 GetUpVector(CustomQuaternion q)
    {
        Vec3 forwardVec = GetForwardVector(q);
        Vec3 rightVec = GetRightVector(q);
        return new Vec3(
            forwardVec.y * rightVec.z - forwardVec.z * rightVec.y,
            forwardVec.z * rightVec.x - forwardVec.x * rightVec.z,
            forwardVec.x * rightVec.y - forwardVec.y * rightVec.x
        );
    }
    public Vec3 down => GetDownVector(this);
    public static Vec3 GetDownVector(CustomQuaternion q)
    {
        Vec3 upVec = GetUpVector(q);
        return new Vec3(
            -upVec.x,
            -upVec.y,
            -upVec.z
        );
    }


    public static CustomQuaternion GetQuaternionFromMatrix(Vec3 x, Vec3 y, Vec3 z)
    {
        //https://www.euclideanspace.com/maths/geometry/rotations/conversions/matrixToQuaternion/
        float m00 = x.x, m01 = y.x, m02 = z.x;
        float m10 = x.y, m11 = y.y, m12 = z.y;
        float m20 = x.z, m21 = y.z, m22 = z.z;
        float trace = m00 + m11 + m22;
        if (trace > 0)
        {
            float s = Mathf.Sqrt(trace + 1) * 2;
            return new CustomQuaternion(0.25f * s, (m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s);
        }
        else if (m00 > m11 && m00 > m22)
        {
            float s = Mathf.Sqrt(1 + m00 - m11 - m22) * 2;
            return new CustomQuaternion((m21 - m12) / s, 0.25f * s, (m01 + m10) / s, (m02 + m20) / s);
        }
        else if (m11 > m22)
        {
            float s = Mathf.Sqrt(1 + m11 - m00 - m22) * 2;
            return new CustomQuaternion((m02 - m20) / s, (m01 + m10) / s, 0.25f * s, (m12 + m21) / s);
        }
        else
        {
            float s = Mathf.Sqrt(1 + m22 - m00 - m11) * 2;
            return new CustomQuaternion((m10 - m01) / s, (m02 + m20) / s, (m12 + m21) / s, 0.25f * s);
        }
    }

    public float[,] GetMatrixFromQuaternion() => GetMatrixFromQuaternion(this);
    public static float[,] GetMatrixFromQuaternion(CustomQuaternion q)
    {
        //https://www.euclideanspace.com/maths/geometry/rotations/conversions/quaternionToMatrix/index.htm
        float sqw = q.w * q.w;
        float sqx = q.x * q.x;
        float sqy = q.y * q.y;
        float sqz = q.z * q.z;
        float invs = 1 / (sqx + sqy + sqz + sqw);
        float[,] matrix = new float[3,3];
        matrix[0,0] = (sqx - sqy - sqz + sqw) * invs;
        matrix[1,1] = (-sqx + sqy - sqz + sqw) * invs;
        matrix[2,2] = (-sqx - sqy + sqz + sqw) * invs;

        float tmp1 = q.x * q.y;
        float tmp2 = q.z * q.w;
        matrix[1,0] = 2.0f * (tmp1 + tmp2) * invs;
        matrix[0,1] = 2.0f * (tmp1 - tmp2) * invs;

        tmp1 = q.x * q.z;
        tmp2 = q.y * q.w;
        matrix[2,0] = 2.0f * (tmp1 - tmp2) * invs;
        matrix[0,2] = 2.0f * (tmp1 + tmp2) * invs;
        tmp1 = q.y * q.z;
        tmp2 = q.x * q.w;
        matrix[2,1] = 2.0f * (tmp1 + tmp2) * invs;
        matrix[1,2] = 2.0f * (tmp1 - tmp2) * invs;

        return matrix;
    }
    
}
