using UnityEngine;
[System.Serializable]
public class Vec3
{
    public float x, y, z; 
    public Vec3(float x, float y, float z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public Vec3()
    {
        this.x = 0;
        this.y = 0;
        this.z = 0;
    }

    public static Vec3 Convert(Vector3 vectorToConvert){return new Vec3(vectorToConvert.x, vectorToConvert.y, vectorToConvert.z);}
    public static Vector3 Convert(Vec3 vectorToConvert) { return new Vector3(vectorToConvert.x, vectorToConvert.y, vectorToConvert.z);}

    public static Vec3 forward => new Vec3( 0, 0, 1);
    public static Vec3 backward => new Vec3(0, 0, -1);

    public static Vec3 up => new Vec3(0, 1, 0);
    public static Vec3 down => new Vec3(0, -1, 0);

    public static Vec3 left => new Vec3(-1, 0, 0);
    public static Vec3 right => new Vec3(1, 0, 0);

    public static Vec3 one => new Vec3(1, 1, 1);
    public static Vec3 zero => new Vec3(0, 0, 0);
    public static Vec3 minus => new Vec3(-1, -1, -1);


    //Operaciones vectoriales sacadas de prácticas de años anteriores
    public static float Magnitude(Vec3 u) => Mathf.Sqrt((u.x * u.x) + (u.y * u.y) + (u.z * u.z));
    public float GetMagnitude() => Magnitude(this); 
    public static float Distance(Vec3 a, Vec3 b) => Magnitude(a - b);

    public static Vec3 operator + (Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vec3 Scale(Vec3 a, Vec3 b) => a * b;
    public static Vec3 operator *(Vec3 a, Vec3 b) => new Vec3(a.x * b.x, a.y * b.y, a.z * b.z);

    public static Vec3 operator +(Vec3 a, float b) => new Vec3(a.x + b, a.y + b, a.z + b);
    public static Vec3 operator -(Vec3 a, float b) => new Vec3(a.x - b, a.y - b, a.z - b);
    public static Vec3 operator *(Vec3 a, float b) => new Vec3(a.x * b, a.y * b, a.z * b);

    public static Vec3 operator /(Vec3 a, float b) => new Vec3(a.x / b, a.y / b, a.z / b);
    public static Vec3 operator +(float b, Vec3 a) => a + b;
    public static Vec3 operator -(float b, Vec3 a) => new Vec3(b - a.x, b - a.y, b - a.z); 
    public static Vec3 operator *(float b, Vec3 a) => a * b;
    public static Vec3 operator /(float b, Vec3 a) => new Vec3(b / a.x, b / a.y, b / a.z);

    public static Vec3 operator -(Vec3 a) => new Vec3(-a.x, -a.y , -a.z);

    //Formula sacada de https://ludobloom.com/tutorials/quaternion.html
    public static Vec3 operator *(CustomQuaternion a, Vec3 b)
    {
        CustomQuaternion vectorQuaternion, inverseQuaternion, result;

        //vectorQuaternion = QUATERNION(vector.x, vector.y, vector.z, 0.0f);
        //inverseQuaternion = Quaternion_inverted(quaternion);
        //result = Quaternion_multiplied(vectorQuaternion, inverseQuaternion);
        //result = Quaternion_multiplied(quaternion, result);
        //return VECTOR3f(result.x, result.y, result.z);
        vectorQuaternion = new CustomQuaternion(0, Vec3.Convert(b));
        inverseQuaternion = a.GetInversedQuaternion();
        result = CustomQuaternion.Multiply(vectorQuaternion, inverseQuaternion);
        result = CustomQuaternion.Multiply(a, result);
        return new Vec3(result.x, result.y, result.z);
    }

    public static float DotProduct(Vec3 a, Vec3 b) => ((a.x * b.x) + (a.y * b.y) + (a.z * b.z));
    
    public void Normalize()
    {
        Vec3 normalizedVector = GetNormalizedVector(new Vec3(x,y,z));
        this.x = normalizedVector.x;
        this.y = normalizedVector.y;
        this.z = normalizedVector.z;
    }

    public static Vec3 GetNormalizedVector(Vec3 u) {
        float magnitude = Magnitude(u);
        if (magnitude != 0)
        {
            return new Vec3(
                u.x / magnitude,
                u.y / magnitude,
                u.z / magnitude
            );
        }
        else
            return Vec3.zero;
    }
    public Vec3 GetNormalizedVector() => GetNormalizedVector(this);

    public Vec3 OrthoProjection(Vec3 v) => OrthoProjection(this, v);
    public static Vec3 OrthoProjection(Vec3 u, Vec3 v)
    {
        float dot = DotProduct(u, v);
        float squaredMagnitude = Magnitude(u) * Magnitude(u);
        return new Vec3(
            (dot / squaredMagnitude) * u.x,
            (dot / squaredMagnitude) * u.y,
            (dot / squaredMagnitude) * u.z
        );
    }
    public Vec3 CrossProduct(Vec3 v) => CrossProduct(this, v);
    public static Vec3 CrossProduct(Vec3 u, Vec3 v) => new Vec3(
          u.y * v.z - v.y * u.z,
          u.z * v.x - v.z * u.x,
          u.x * v.y - v.x * u.y
     );

    //https://es.onlinemschool.com/math/library/vector/angl/
    public float GetVectorAngleDif(Vec3 v) => GetVectorAngleDif(this, v);
    public static float GetVectorAngleDif(Vec3 u, Vec3 v)
    {
        float uv = ((u.x*v.x) + (u.y*v.y) + (u.z*v.z));
        float umag  = Magnitude(u);
        float vmag = Magnitude(v);
        return uv/(umag*vmag);
    }
}
