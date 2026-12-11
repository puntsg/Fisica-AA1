using Unity.VisualScripting;
using UnityEngine;

public class CustomTransform : MonoBehaviour
{
    [Header("Params")]
    public Vec3 position;
    public CustomQuaternion rotation;
    [Header("Config/Apply")]
    public bool applyPosOnUpdate = true;
    public bool applyRotationOnUpdate = true;
    [Header("Config/Obtain")]
    public bool obtainPosOnUpdate = true;
    public bool obtainRotationOnUpdate = true;

    private void Awake(){CopyTransform(this.transform);}
    
    void FixedUpdate()
    {
            //Apply
            if (applyPosOnUpdate)
                transform.position = Vec3.Convert(position);
            if (applyRotationOnUpdate)
                transform.rotation = CustomQuaternion.Convert(rotation);

            //Obtain
            if (obtainPosOnUpdate)
                position = Vec3.Convert(transform.position);
            if (obtainRotationOnUpdate)
                rotation = CustomQuaternion.Convert(transform.rotation);
     }

    void CopyTransform(Transform transformToCopy)
    {
        position = Vec3.Convert(transformToCopy.position);
        rotation = CustomQuaternion.Convert(transformToCopy.rotation);
    }


    //https://gamedev.stackexchange.com/questions/190054/how-to-calculate-the-forward-up-right-vectors-using-the-rotation-angles
    //pitch x, yaw y, roll z
    
    //Fwd, bwd
    public Vec3 forward => GetForwardVector();
    Vec3 GetForwardVector()
    {
        Vec3 eulerRot = rotation.ToEuler();
        return new Vec3(
            Mathf.Cos(eulerRot.x) * Mathf.Sin(eulerRot.y),
            -Mathf.Sin(eulerRot.x),
            Mathf.Cos(eulerRot.x) * Mathf.Cos(eulerRot.y)
        );
    }
    public Vec3 backward => GetBackwardVector();
    Vec3 GetBackwardVector()
    {
        return new Vec3(
            -this.forward.x,
            -this.forward.y,
            -this.forward.z
        );
    }

    //Right/Left
    public Vec3 right => GetRightVector();
    Vec3 GetRightVector()
    {
        Vec3 eulerRot = rotation.ToEuler();
        return new Vec3(
            Mathf.Cos(eulerRot.y) * Mathf.Cos(eulerRot.z) + Mathf.Sin(eulerRot.y) * Mathf.Sin(eulerRot.x) * Mathf.Sin(eulerRot.z),
            Mathf.Cos(eulerRot.x) * Mathf.Sin(eulerRot.z),
            -Mathf.Sin(eulerRot.y) * Mathf.Cos(eulerRot.z) + Mathf.Cos(eulerRot.y) * Mathf.Sin(eulerRot.x) * Mathf.Sin(eulerRot.z)
        );
    }
    public Vec3 left => GetLeftVector();
    Vec3 GetLeftVector()
    {
        return new Vec3(
            -this.right.x,
            -this.right.y,
            -this.right.z
        );
    }


    //Up Down
    public Vec3 up => GetUpVector();
    Vec3 GetUpVector()
    {
        return new Vec3(
            forward.y * right.z - forward.z * right.y,
            forward.z * right.x - forward.x * right.z,
            forward.x * right.y - forward.y * right.x
        );
    }
    public Vec3 down => GetDownVector();
    Vec3 GetDownVector()
    {
        return new Vec3(
            -this.up.x,
            -this.up.y,
            -this.up.z
        );
    }
}
