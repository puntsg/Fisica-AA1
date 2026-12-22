using System.Collections.Generic;
using UnityEngine;

public enum MoveType
{
    A_Andar,
    B_Saltar,
    C_Balancear
}

[System.Serializable]
public class SpideyWaypoint
{
    public Transform point;
    public MoveType type;
}

public class Spidey : MonoBehaviour
{
    enum State { Walking, Hopping, Jumping, Rising, Swinging, Falling, Finished }

    [Header("Recorrido (se ejecuta en orden)")]
    public List<SpideyWaypoint> waypoints = new List<SpideyWaypoint>();
    public bool loop = true;

    [Header("Caminar (A) - ignora solo la Y del punto")]
    public float walkSpeed = 3f;
    public float arrivalDistance = 0.1f;

    [Header("Salto (B)")]
    public float jumpFlightTime = 1f;
    public float maxJumpFlightTime = 2.5f;

    [Header("Balanceo (C): péndulo colgado de C")]
    public float hangHeight = 1f;
    public float maxSwingRise = 1.2f;
    public float swingStartAngle = 50f;
    public float swingCycles = 1f;
    public float swingSpeed = 1f;
    public float riseTime = 0.6f;
    public float releaseDistance = 5f;
    public float maxSwingTime = 12f;
    public float releaseDrag = 2f;
    public float fallGravityMultiplier = 2f;

    [Header("Obstáculos")]
    public LayerMask obstacleLayers;
    public float probeHeight = 0.5f;
    public float probeRadius = 0.3f;
    public float obstacleLookAhead = 0.8f;
    public float hopClearance = 0.3f;
    public float hopLandingMargin = 0.4f;

    [Header("Física")]
    public float gravity = 9.81f;

    [Header("Rotación")]
    [SerializeField] GameObject otto;
    [SerializeField] bool lookAtOtto = false;
    public float turnSpeed = 8f;

    [Header("Animaciones (nombres de los estados del Animator)")]
    [SerializeField] Animator animator;
    public string animIdle = "Idle";
    public string animWalk = "Walk";
    public string animRun = "Run";
    public string animJump = "Jump";
    public string animJumpDown = "JumpDown";
    public string animSwing = "Swing";
    public string animFall = "Land";
    public float runSpeedThreshold = 4f;
    public float animBlendTime = 0.2f;
    public float locomotionAnimSpeed = 1f;

    State state;
    string currentAnim;
    int currentIndex = -1;
    float timer;
    Vector3 velocity;
    Vector3 faceDir;
    Transform currentTarget;
    float groundY;

    Vector3 arcStart, arcV0, arcEnd;
    float arcTime;

    Vector3 swingAnchor, swingDirH;
    Vector3 riseStart, riseEnd;
    float swingLength;
    float swingMaxAngle;
    float swingAngle;
    float swingOmega;
    float swingTraveled;
    Transform swingNext;
    MoveType swingNextType;

    void Start()
    {
        groundY = transform.position.y;
        faceDir = transform.forward;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;

        NextWaypoint();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        switch (state)
        {
            case State.Walking: UpdateWalk(dt); break;
            case State.Hopping: UpdateArc(dt, true); break;
            case State.Jumping: UpdateArc(dt, false); break;
            case State.Rising: UpdateRise(dt); break;
            case State.Swinging: UpdateSwing(dt); break;
            case State.Falling: UpdateFalling(dt); break;
        }

        UpdateAnimation();
        UpdateRotation(dt);
    }

    void NextWaypoint()
    {
        if (waypoints == null || waypoints.Count == 0 || !AnyValidWaypoint())
        {
            state = State.Finished;
            return;
        }

        do
        {
            currentIndex++;
            if (currentIndex >= waypoints.Count)
            {
                if (!loop) { state = State.Finished; return; }
                currentIndex = 0;
            }
        }
        while (waypoints[currentIndex] == null || waypoints[currentIndex].point == null);

        SpideyWaypoint wp = waypoints[currentIndex];
        currentTarget = wp.point;

        switch (wp.type)
        {
            case MoveType.A_Andar: state = State.Walking; break;
            case MoveType.B_Saltar: StartJump(); break;
            case MoveType.C_Balancear: StartSwing(); break;
        }
    }

    bool AnyValidWaypoint()
    {
        foreach (var w in waypoints)
            if (w != null && w.point != null) return true;
        return false;
    }

    SpideyWaypoint PeekNext()
    {
        int i = currentIndex;
        for (int n = 0; n < waypoints.Count; n++)
        {
            i++;
            if (i >= waypoints.Count)
            {
                if (!loop) return null;
                i = 0;
            }
            if (waypoints[i] != null && waypoints[i].point != null) return waypoints[i];
        }
        return null;
    }

    void UpdateWalk(float dt)
    {
        Vector3 pos = transform.position;
        Vector3 toTarget = currentTarget.position - pos;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist <= arrivalDistance)
        {
            NextWaypoint();
            return;
        }

        Vector3 dir = toTarget / dist;
        faceDir = dir;
        float step = Mathf.Min(walkSpeed * dt, dist);
        animator.SetFloat("speed",step * 10);
        if (obstacleLayers.value != 0)
        {
            Vector3 origin = pos + Vector3.up * probeHeight;
            float lookAhead = Mathf.Min(obstacleLookAhead, dist);

            if (Physics.SphereCast(origin, probeRadius, dir, out RaycastHit hit, lookAhead, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                Bounds b = hit.collider.bounds;

                float centerProj = Vector3.Dot(b.center - pos, dir);
                float extent = Mathf.Abs(dir.x) * b.extents.x + Mathf.Abs(dir.z) * b.extents.z;
                float landDist = centerProj + extent + hopLandingMargin;

                if (dist >= landDist) StartHop(dir, landDist, b.max.y);
                else NextWaypoint();
                return;
            }
        }

        transform.position = pos + dir * step;
    }

    void StartHop(Vector3 dir, float landDist, float obstacleTopY)
    {
        state = State.Hopping;
        timer = 0f;
        arcStart = transform.position;
        arcEnd = new Vector3(arcStart.x + dir.x * landDist, arcStart.y, arcStart.z + dir.z * landDist);

        float height = Mathf.Max(obstacleTopY - arcStart.y + hopClearance, 0.5f);
        float vy = Mathf.Sqrt(2f * gravity * height);
        arcTime = 2f * vy / gravity;
        arcV0 = new Vector3((arcEnd.x - arcStart.x) / arcTime, vy, (arcEnd.z - arcStart.z) / arcTime);
    }

    void StartJump()
    {
        state = State.Jumping;
        timer = 0f;
        arcStart = transform.position;
        arcEnd = currentTarget.position;
        Vector3 delta = arcEnd - arcStart;

        arcTime = jumpFlightTime;
        arcV0 = JumpVelocity(delta, arcTime);

        if (obstacleLayers.value != 0)
        {
            for (float t = jumpFlightTime; t <= maxJumpFlightTime; t += 0.1f)
            {
                Vector3 v = JumpVelocity(delta, t);
                if (ArcIsClear(arcStart, v, t))
                {
                    arcTime = t;
                    arcV0 = v;
                    break;
                }
            }
        }

        Vector3 horiz = new Vector3(arcV0.x, 0f, arcV0.z);
        if (horiz.sqrMagnitude > 0.0001f) faceDir = horiz.normalized;
    }

    Vector3 JumpVelocity(Vector3 delta, float T)
    {
        return delta / T + Vector3.up * (0.5f * gravity * T);
    }

    bool ArcIsClear(Vector3 start, Vector3 v0, float T)
    {
        const int samples = 20;
        for (int i = 1; i < samples; i++)
        {
            float t = T * i / samples;
            Vector3 p = start + v0 * t + Vector3.down * (0.5f * gravity * t * t);
            if (Physics.CheckSphere(p + Vector3.up * probeHeight, probeRadius, obstacleLayers, QueryTriggerInteraction.Ignore))
                return false;
        }
        return true;
    }

    void UpdateArc(float dt, bool isHop)
    {
        timer += dt;
        float t = Mathf.Min(timer, arcTime);
        transform.position = arcStart + arcV0 * t + Vector3.down * (0.5f * gravity * t * t);

        if (timer >= arcTime)
        {
            transform.position = arcEnd;
            if (isHop)
            {
                state = State.Walking;
            }
            else
            {
                groundY = arcEnd.y;
                NextWaypoint();
            }
        }
    }

    Vector3 PendulumPos(float theta)
    {
        return swingAnchor + swingLength * (Vector3.down * Mathf.Cos(theta) + swingDirH * Mathf.Sin(theta));
    }

    void StartSwing()
    {
        state = State.Rising;
        timer = 0f;
        swingAnchor = currentTarget.position;
        riseStart = transform.position;

        SpideyWaypoint next = PeekNext();
        swingNext = next != null ? next.point : null;
        swingNextType = next != null ? next.type : MoveType.A_Andar;

        Vector3 d = swingNext != null ? swingNext.position - swingAnchor : faceDir;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) { d = faceDir; d.y = 0f; }
        if (d.sqrMagnitude < 0.01f) d = Vector3.right;
        swingDirH = d.normalized;

        swingLength = swingAnchor.y - (groundY + hangHeight);
        if (swingLength < 1f)
        {
            Debug.LogWarning("Spidey: el punto C está demasiado bajo para hangHeight; súbelo o reduce hangHeight.");
            swingLength = 1f;
        }

        float cosLimit = Mathf.Clamp(1f - maxSwingRise / swingLength, -1f, 1f);
        float angleLimit = Mathf.Acos(cosLimit);
        swingMaxAngle = Mathf.Max(Mathf.Min(swingStartAngle * Mathf.Deg2Rad, angleLimit), 0.1f);

        swingAngle = -swingMaxAngle;
        swingOmega = 0f;
        swingTraveled = 0f;
        riseEnd = PendulumPos(swingAngle);
    }

    void UpdateRise(float dt)
    {
        timer += dt;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer / Mathf.Max(riseTime, 0.01f)));
        transform.position = Vector3.Lerp(riseStart, riseEnd, k);

        Vector3 horiz = new Vector3(riseEnd.x - riseStart.x, 0f, riseEnd.z - riseStart.z);
        if (horiz.sqrMagnitude > 0.01f) faceDir = horiz.normalized;

        if (timer >= riseTime)
        {
            state = State.Swinging;
            timer = 0f;
        }
    }

    void UpdateSwing(float dt)
    {
        timer += dt;

        float remaining = dt * swingSpeed;
        while (remaining > 0f)
        {
            float h = Mathf.Min(remaining, 0.005f);
            swingOmega += -(gravity / swingLength) * Mathf.Sin(swingAngle) * h;
            swingAngle += swingOmega * h;
            swingTraveled += Mathf.Abs(swingOmega * h);
            remaining -= h;
        }

        Vector3 newPos = PendulumPos(swingAngle);

        float omegaReal = swingOmega * swingSpeed;
        Vector3 v = swingLength * omegaReal * (Vector3.up * Mathf.Sin(swingAngle) + swingDirH * Mathf.Cos(swingAngle));

        transform.position = newPos;

        Vector3 horiz = new Vector3(v.x, 0f, v.z);
        if (horiz.sqrMagnitude > 0.01f) faceDir = horiz.normalized;

        bool cyclesDone = swingTraveled >= swingCycles * 4f * swingMaxAngle;
        bool movingToward = swingOmega > 0f;

        if (cyclesDone && movingToward)
        {
            bool release;
            if (swingNext == null)
            {
                release = swingAngle >= 0f;
            }
            else
            {
                Vector3 toNext = swingNext.position - transform.position;
                toNext.y = 0f;
                release = toNext.magnitude <= releaseDistance || timer >= maxSwingTime;
            }

            if (release) ReleaseSwing(v);
        }
    }

    void ReleaseSwing(Vector3 v)
    {
        velocity = v;

        if (swingNext != null && swingNextType != MoveType.A_Andar)
            NextWaypoint();
        else
            state = State.Falling;
    }

    void UpdateFalling(float dt)
    {
        float drag = Mathf.Max(0f, 1f - releaseDrag * dt);
        velocity.x *= drag;
        velocity.z *= drag;
        velocity += Vector3.down * gravity * fallGravityMultiplier * dt;

        Vector3 pos = transform.position + velocity * dt;

        if (pos.y <= groundY)
        {
            pos.y = groundY;
            velocity = Vector3.zero;
            transform.position = pos;
            NextWaypoint();
            return;
        }
        transform.position = pos;
    }

    void UpdateAnimation()
    {
        if (animator == null) return;

        //string locomotion = walkSpeed >= runSpeedThreshold ? animRun : animWalk;
        string locomotion = "IdleWalkRun";
        string target;
        switch (state)
        {
            case State.Walking:
                target = locomotion;
                break;
            case State.Hopping:
                target = string.IsNullOrEmpty(animJump) ? locomotion : animJump;
                break;
            case State.Jumping:
                bool descending = arcV0.y - gravity * timer < 0f;
                target = descending && !string.IsNullOrEmpty(animJumpDown) ? animJumpDown : animJump;
                break;
            case State.Rising:
            case State.Swinging:
                target = animSwing;
                break;
            case State.Falling:
                target = animFall;
                break;
            default:
                //target = animIdle;
                target = "IdleWalkRun";
                break;
        }

        //if (string.IsNullOrEmpty(target)) target = animIdle;

        animator.speed = state == State.Walking ? locomotionAnimSpeed : 1f;

        if (target == currentAnim) return;
        currentAnim = target;
        animator.CrossFadeInFixedTime(target, animBlendTime);
    }

    void UpdateRotation(float dt)
    {
        if (lookAtOtto && otto != null)
        {
            transform.rotation = CustomQuaternion.Convert(Rotator.LookAt(this.gameObject, otto));
        }
        else if (faceDir.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(faceDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * dt);
        }
    }

    void OnDrawGizmos()
    {
        if (waypoints == null) return;

        float baseY = Application.isPlaying ? groundY : transform.position.y;

        Vector3 prev = transform.position;
        for (int i = 0; i < waypoints.Count; i++)
        {
            var wp = waypoints[i];
            if (wp == null || wp.point == null) continue;

            switch (wp.type)
            {
                case MoveType.A_Andar: Gizmos.color = Color.green; break;
                case MoveType.B_Saltar: Gizmos.color = Color.yellow; break;
                case MoveType.C_Balancear: Gizmos.color = Color.cyan; break;
            }
            Gizmos.DrawWireSphere(wp.point.position, 0.3f);
            Gizmos.DrawLine(prev, wp.point.position);
            prev = wp.point.position;

            if (wp.type == MoveType.C_Balancear)
            {
                Vector3 low = new Vector3(wp.point.position.x, baseY + hangHeight, wp.point.position.z);
                Gizmos.DrawLine(wp.point.position, low);
                Gizmos.DrawWireSphere(low, 0.15f);
            }
        }
    }
}