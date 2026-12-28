using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class AABB : MonoBehaviour
{
    [Serializable] public enum ECollisionShape { CUBIC, SPHERE }

    public ECollisionShape collisionShape;
    public string collisionTag;

    public bool debugAABB;
    public float sphereRadius;
    public Vector3 offset;
    public Vector3 boxSize;
    public bool isStatic;
    public Vec3 center => GetCenter();
    Vec3 GetCenter()
    {
        return Vec3.Convert(transform.position) + GetRotatedCollission(Vec3.Convert(offset));
    }
    Vec3 GetRotatedCollission(Vec3 v)
    {
        return Rotator.QuaternionRot(v, CustomQuaternion.Convert(transform.rotation));
    }
    Vec3 GetWorldCenter()
    {
        Vec3 x = GetRotatedCollission(new Vec3(boxSize.x / 2.0f, 0, 0));
        Vec3 y = GetRotatedCollission(new Vec3(0, boxSize.y / 2.0f, 0));
        Vec3 z = GetRotatedCollission(new Vec3(0, 0, boxSize.z / 2.0f));
        return new Vec3(
            Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
    }

    public bool collisionEnabled, triggered;

    public List<GameObject> collidedObjects;
    [NonSerialized] public List<GameObject> previousObjects;
    public UnityEvent<GameObject> oncollisionEntrer;
    public UnityEvent<GameObject> oncollisionExit;

    private void Start(){CollisionManager.instance.colliders.Add(this); }
    private void OnDestroy(){ 
        if (CollisionManager.instance != null) 
            CollisionManager.instance.colliders.Remove(this); 
    }
    public bool CollidesWith(AABB other) => CollidesWith(other, out Vec3 normal, out float penetration);

    public bool CollidesWith(AABB other, out Vec3 normal, out float penetration)
    {
        if (collisionShape == ECollisionShape.SPHERE && other.collisionShape == ECollisionShape.SPHERE)
            return SphereSphereCollision(other, out normal, out penetration);
        if (collisionShape == ECollisionShape.SPHERE && other.collisionShape == ECollisionShape.CUBIC)
            return SphereBoxCollision(other, out normal, out penetration);
        if (collisionShape == ECollisionShape.CUBIC && other.collisionShape == ECollisionShape.SPHERE)
        {
            bool collides = other.SphereBoxCollision(this, out normal, out penetration);
            normal = -normal;
            return collides;
        }
        return BoxBoxCollision(other, out normal, out penetration);
    }

    public bool SphereSphereCollision(AABB other, out Vec3 normal, out float penetration)
    {

        Vec3 diff = center - other.center;
        float distance = diff.GetMagnitude();
        penetration = sphereRadius + other.sphereRadius - distance;
        normal = distance > 0 ? diff / distance : Vec3.up;
        return penetration > 0;
    }

    bool SphereVsSphere(AABB other)
    {
        float dx = other.center.x - center.x;
        float dy = other.center.y - center.y;
        float dz = other.center.z - center.z;
        float distance = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        float radius = sphereRadius + other.sphereRadius;
        return (distance < radius);
    }

    bool BoxVsBox(AABB other)
    {
        //Colision caja-caja (AABB) : solapamiento min y max en los 3 ejes
        Vec3 aMin = center - GetWorldCenter();
        Vec3 aMax = center + GetWorldCenter();
        Vec3 bMin = other.center - other.GetWorldCenter();
        Vec3 bMax = other.center + other.GetWorldCenter();

        if (aMin.x > bMax.x)
            return false;
        if (aMax.x < bMin.x)
            return false;
        if (aMin.y > bMax.y) 
            return false;
        if (aMax.y < bMin.y)
            return false;
        if (aMin.z > bMax.z) 
            return false;
        if (aMax.z < bMin.z) 
            return false;
        return true;
    }

    bool SphereVsBox(AABB box)
    {
        Vec3 normal;
        float penetration;
        return SphereBoxCollision(box, out normal, out penetration);
    }
    public bool BoxBoxCollision(AABB box, out Vec3 normal, out float penetration)
    {
        Vec3 diff = center - box.center;
        Vec3 half = GetWorldCenter() + box.GetWorldCenter();

        float x = half.x - Mathf.Abs(diff.x);
        float y = half.y - Mathf.Abs(diff.y);
        float z = half.z - Mathf.Abs(diff.z);

        penetration = Mathf.Min(x, y, z);

        if (penetration == x)
        {
            if(diff.x > 0)
                normal = Vec3.right;
            else
                normal = Vec3.left;
        }
        else if (penetration == y)
        {
            if (diff.y > 0)
                normal = Vec3.up;
            else
                normal = Vec3.down;
        }
        else {
            if (diff.z > 0)
                normal = Vec3.forward;
            else
                normal = Vec3.backward;
        }
            

        return penetration > 0f;
    }
    public bool SphereBoxCollision(AABB box, out Vec3 normal, out float penetration)
    {
        Matrix4x4 m = Matrix4x4.TRS(Vec3.Convert(box.center), box.transform.rotation, Vector3.one);
        Vec3 local = Vec3.Convert(m.inverse.MultiplyPoint3x4(Vec3.Convert(center)));

        Vec3 half = Vec3.Convert(box.boxSize) / 2.0f;
        Vec3 clamped = local;
        clamped.x = Mathf.Clamp(local.x, -half.x, half.x);
        clamped.y = Mathf.Clamp(local.y, -half.y, half.y);
        clamped.z = Mathf.Clamp(local.z, -half.z, half.z);

        //Colision esfera-caja (OBB) :  distancia < radio = colision
        Vec3 closest = Vec3.Convert(m.MultiplyPoint3x4(Vec3.Convert(clamped)));
        Vec3 diff = center - closest;
        float distance = diff.GetMagnitude();

        //normal = box.transform.up;
        normal = CustomQuaternion.GetUpVector(CustomQuaternion.Convert(box.transform.rotation));
        penetration = 0f;
        if (distance >= sphereRadius) 
            return false;
        if (distance > 0.00001f) 
            normal = diff / distance;
        penetration = sphereRadius - distance;
        return true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = Matrix4x4.TRS(Vec3.Convert(center), transform.rotation, Vector3.one);
        if (collisionShape == ECollisionShape.SPHERE)
            Gizmos.DrawWireSphere(Vector3.zero, sphereRadius);
        else
            DrawCube(Vec3.zero, Vec3.Convert(boxSize));
        Gizmos.matrix = Matrix4x4.identity;
    }

    void DrawCube(Vec3 center, Vec3 dimensions)
    {
        Vec3[] corners = new Vec3[8]
        {
            center + new Vec3(-0.5f * dimensions.x, -0.5f * dimensions.y, -0.5f * dimensions.z),
            center + new Vec3( 0.5f * dimensions.x, -0.5f * dimensions.y, -0.5f * dimensions.z),
            center + new Vec3( 0.5f * dimensions.x,  0.5f * dimensions.y, -0.5f * dimensions.z),
            center + new Vec3(-0.5f * dimensions.x,  0.5f * dimensions.y, -0.5f * dimensions.z),
            center + new Vec3(-0.5f * dimensions.x, -0.5f * dimensions.y,  0.5f * dimensions.z),
            center + new Vec3( 0.5f * dimensions.x, -0.5f * dimensions.y,  0.5f * dimensions.z),
            center + new Vec3( 0.5f * dimensions.x,  0.5f * dimensions.y,  0.5f * dimensions.z),
            center + new Vec3(-0.5f * dimensions.x,  0.5f * dimensions.y,  0.5f * dimensions.z),
        };

        // back face
        Gizmos.DrawLine(Vec3.Convert(corners[0]), Vec3.Convert(corners[1]));
        Gizmos.DrawLine(Vec3.Convert(corners[1]), Vec3.Convert(corners[2]));
        Gizmos.DrawLine(Vec3.Convert(corners[2]), Vec3.Convert(corners[3]));
        Gizmos.DrawLine(Vec3.Convert(corners[3]), Vec3.Convert(corners[0]));
        // front face
        Gizmos.DrawLine(Vec3.Convert(corners[4]), Vec3.Convert(corners[5]));
        Gizmos.DrawLine(Vec3.Convert(corners[5]), Vec3.Convert(corners[6]));
        Gizmos.DrawLine(Vec3.Convert(corners[6]), Vec3.Convert(corners[7]));
        Gizmos.DrawLine(Vec3.Convert(corners[7]), Vec3.Convert(corners[4]));
        // connecting edges
        Gizmos.DrawLine(Vec3.Convert(corners[0]), Vec3.Convert(corners[4]));
        Gizmos.DrawLine(Vec3.Convert(corners[1]), Vec3.Convert(corners[5]));
        Gizmos.DrawLine(Vec3.Convert(corners[2]), Vec3.Convert(corners[6]));
        Gizmos.DrawLine(Vec3.Convert(corners[3]), Vec3.Convert(corners[7]));
    }
}
