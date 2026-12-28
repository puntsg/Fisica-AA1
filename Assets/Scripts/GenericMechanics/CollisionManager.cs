using System.Collections.Generic;
using UnityEngine;

public class CollisionManager : MonoBehaviour
{
    public static CollisionManager instance;
    public List<AABB> colliders = new List<AABB>();

    private void Awake(){instance = this;}

    void FixedUpdate()
    {
        for (int i = 0; i < colliders.Count; i++)
        {
            colliders[i].previousObjects = new List<GameObject>(colliders[i].collidedObjects);
            colliders[i].collidedObjects.Clear();
            colliders[i].triggered = false;
        }

        for (int i = 0; i < colliders.Count; i++)
        {
            for (int j = i + 1; j < colliders.Count; j++)
            {
                AABB a = colliders[i];
                AABB b = colliders[j];

                if (a.isStatic == false || b.isStatic == false)
                {
                    if (a.CollidesWith(b))
                    {
                        a.collidedObjects.Add(b.gameObject);
                        b.collidedObjects.Add(a.gameObject);
                        a.triggered = true;
                        b.triggered = true;
                        ResolveCollision(a, b);
                    }
                }
            }
        }

        foreach (AABB collision in colliders)
        {
            foreach (GameObject go in collision.collidedObjects)
                if (!collision.previousObjects.Contains(go))
                    collision.oncollisionEntrer.Invoke(go);

            foreach (GameObject go in collision.previousObjects)
                if (!collision.collidedObjects.Contains(go))
                    collision.oncollisionExit.Invoke(go);
        }

    }
    public Vec3 ResolveCollision(AABB collision, Transform root, Vec3 velocity)
    {
        foreach (AABB other in colliders)
        {
            if (other.isStatic && collision.CollidesWith(other, out Vec3 normal, out float penetration))
            {
                root.position = Vec3.Convert(Vec3.Convert(root.position) + normal * penetration);

                float against = Vec3.DotProduct(velocity, normal);
                if (against < 0)
                    velocity = velocity - normal * against;
            }
        }
        return velocity;
    }
    public void ResolveBoxCollision(AABB box)
    {
        for (int i = 0; i < colliders.Count; i++)
        {
            Vec3 normal;
            float penetration;
            if (colliders[i].isStatic && box.BoxBoxCollision(colliders[i], out normal, out penetration))
                box.transform.position = Vec3.Convert(Vec3.Convert(box.transform.position) + normal * penetration);
        }
    }
    public void ResolveCollision(AABB a, Vec3 checkPos) {
        foreach(AABB collider in colliders)
        {
            Vec3 normal;
            float penetration;
            if (collider.isStatic)
            {

            }
        } 
    }
    public void ResolveCollision(AABB a, AABB b)
    {
        AABB sphere = null;
        AABB box = null;

        if (a.collisionShape == AABB.ECollisionShape.SPHERE && b.collisionShape == AABB.ECollisionShape.CUBIC)
        {
            sphere = a;
            box = b;
        }
        if (a.collisionShape == AABB.ECollisionShape.CUBIC && b.collisionShape == AABB.ECollisionShape.SPHERE)
        {
            sphere = b;
            box = a;
        }
        if (sphere == null) return;

        if (sphere.TryGetComponent(out Body body))
        {
            Vec3 normal;
            float penetration;
            if (sphere.SphereBoxCollision(box, out normal, out penetration))
            {
                body.targetposition += normal * penetration;
                body.transform.position = Vec3.Convert(body.targetposition);

                float vn = Vec3.DotProduct(body.targetvelocity, normal);
                if (vn < 0f)
                {
                    Vec3 vNormal = vn * normal;
                    Vec3 vTangent = body.targetvelocity - vNormal;

                    float restitution = 0f;
                    float friction = 0f;
                    if (box.TryGetComponent(out Surface surface))
                    {
                        friction = surface.friction;
                        restitution = surface.restitution;
                    }
                    friction = Mathf.Clamp01(friction);

                    //Rozamiento viscoso (decaimiento exponencial) + coef. de restitucion : v = v_tangente * (1 - friccion)^dt  -  v_normal * restitucion
                    body.targetvelocity = vTangent * Mathf.Pow(1f - friction, Time.fixedDeltaTime) - vNormal * restitution;
                }
            }
        }
    }
}
