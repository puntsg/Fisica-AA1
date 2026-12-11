using UnityEngine;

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
}
