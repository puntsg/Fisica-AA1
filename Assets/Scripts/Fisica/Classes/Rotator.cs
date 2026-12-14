using UnityEngine;

public static class Rotator
{
    public static Vector2 Complex2DRotation(Vector2 p, float angle)
    {
        ComplexNum z = new ComplexNum(p.x,p.y);
        ComplexNum alpha = new ComplexNum(
            Mathf.Cos(angle),
            Mathf.Sin(angle)
        );
        ComplexNum result = ComplexNum.Multiply(alpha,z);
        return new Vector2(result.real, result.img);    
    }
    public static Vector2 Rotate2DVector(Vector2 p, float angle)
    {
        float c = Mathf.Cos(angle);
        float s = Mathf.Sin(angle);

        float new_x = c * p.x - s * p.y;
        float new_y = s * p.x + c * p.y;

        return new Vector2(new_x,new_y);
    }
    public static Vector3 Rotate3DVector(Vector3 p, Vector3 angles)
    {
        float xc = Mathf.Cos(angles.x), xs = Mathf.Sin(angles.x);
        float yc = Mathf.Cos(angles.y), ys = Mathf.Sin(angles.y);
        float zc = Mathf.Cos(angles.z), zs = Mathf.Sin(angles.z);

        float x = p.x, y = p.y, z = p.z;
        float tx, ty, tz;

        tx = zc * x - zs * y;
        ty = zs * x + zc * y;
        x = tx; y = ty;

        ty = xc * y - xs * z;
        tz = xs * y + xc * z;
        y = ty; z = tz;

        tx = yc * x + ys * z;
        tz = -ys * x + yc * z;
        x = tx; z = tz;

        return new Vector3(x, y, z);
    }

    public static Vector3 QuaternionRot(Vector3 p, float angle, Vector3 axis)
    {


        CustomQuaternion q = new CustomQuaternion(0, p.x, p.y, p.z);

        axis.Normalize();

        float c = Mathf.Cos((float)(angle * 0.5));
        float s = Mathf.Sin((float)(angle * 0.5));

        CustomQuaternion alpha = new CustomQuaternion(c, axis.x * s, axis.y * s, axis.z * s);
        CustomQuaternion inverse_alpha = alpha.GetConjugatedQuaternion();

        CustomQuaternion result = CustomQuaternion.Multiply(alpha, CustomQuaternion.Multiply(q, inverse_alpha));

        return new Vector3(result.x, result.y, result.z);


    }


    public static Vector3 QuaternionRot(Vector3 p, CustomQuaternion q)
    {

        q = q.Normalize();
        CustomQuaternion p_quat = new CustomQuaternion(0.0f, p.x, p.y, p.z);
        CustomQuaternion inverse_q = q.GetConjugatedQuaternion();

        CustomQuaternion result = CustomQuaternion.Multiply(q, CustomQuaternion.Multiply(p_quat, inverse_q));

        return new Vector3(result.x, result.y, result.z);
    }

    //https://medium.com/@sofihasan.sh/understanding-the-lookat-function-a-powerful-tool-for-orienting-3d-objects-fac5bf8f0f7f
    public static CustomQuaternion LookAt(GameObject looker, GameObject target) 
    {
        //Paso1
        Vec3 lookerPos = Vec3.Convert(looker.transform.position);
        Vec3 targetPos = Vec3.Convert(target.transform.position);
        Vec3 forwardVector = targetPos - lookerPos;
        //paso 2
        Vec3 normalizedForwardVector = forwardVector.GetNormalizedVector();
        //paso 3
        Vec3 worldUp = Vec3.up;
        Vec3 rightVector = worldUp.CrossProduct(normalizedForwardVector).GetNormalizedVector();
        //Paso 4
        Vec3 upVector = normalizedForwardVector.CrossProduct(rightVector);
        //paso5
        float m00 = rightVector.x, m01 = upVector.x, m02 = normalizedForwardVector.x;
        float m10 = rightVector.y, m11 = upVector.y, m12 = normalizedForwardVector.y;
        float m20 = rightVector.z, m21 = upVector.z, m22 = normalizedForwardVector.z;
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

}
