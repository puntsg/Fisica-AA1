using UnityEngine;

public class Body : MonoBehaviour
{
    public float mass = 1f;
    public Vec3 size = Vec3.one;
    public Vec3 initialPosition = Vec3.zero;
    public Vec3 initialVelocity = Vec3.zero;
    public Vec3 initialRotation = Vec3.zero;

    public Vec3 targetposition;
    public Vec3 targetvelocity;
    public Vec3 targetnetForce;
    public Vec3 acceleration;

    public enum EIntegrationMode { Euler, Verlet }
    public EIntegrationMode integrationMode = EIntegrationMode.Euler;

    protected virtual void Start()
    {
        targetposition = initialPosition;
        targetvelocity = initialVelocity;
        transform.position = Vec3.Convert(targetposition);
    }

    public void UpdateBody()
    {
        //https://upcommons.upc.edu/entities/publication/d35eb57c-cad3-4eed-8e09-e9c68be85745
        //https://upcommons.upc.edu/server/api/core/bitstreams/10ecac9f-1a2e-455a-a4a1-1cd1159840ce/content
        //Segunda ley de Newton : Fuerza = masa * aceleracion  ->  aceleracion = Fuerza / masa
        Vec3 acc = targetnetForce / mass;
        float dt = Time.deltaTime * GeneralParams.instance.timeMultiplier;
        if (integrationMode == EIntegrationMode.Verlet)
        {
            //Integracion de Verlet : posicion = posicion + velocidad*dt + 0.5 * aceleracion * dt^2
            targetposition += targetvelocity * dt + 0.5f * acc * dt * dt;
            targetvelocity += acc * dt;
        }
        else
        {
            //Euler: velocidad = velocidad + aceleracion*dt ; posicion = posicion + velocidad*dt
            targetvelocity += acc * dt;
            targetposition += targetvelocity * dt;
        }
        transform.position = Vec3.Convert(targetposition);
        targetnetForce = Vec3.zero;
    }

    public void UpdateVelocity(float dt)
    {
        //Segunda ley de Newton : aceleracion = Fuerza / masa
        Vec3 newAcceleration = targetnetForce / mass;
        //Velocity Verlet (velocidad) : velocidad = velocidad + 0.5 * (aceleracion_vieja + aceleracion_nueva) * dt
        targetvelocity += 0.5f * (acceleration + newAcceleration) * dt;
        acceleration = newAcceleration;
        targetnetForce = Vec3.zero;
    }
    //Aqui el codigo esta duplicado porque acabe mezclando un timeStep propio y el nativo de unity(Time.deltTime) y petaba un poco al modificar la escala de tiempo
    public void UpdatePosition(float dt)
    {
        //Velocity Verlet (posicion) : posicion = posicion + velocidad*dt + 0.5 * aceleracion * dt^2
        targetposition += targetvelocity * dt + 0.5f * acceleration * dt * dt;
        transform.position = Vec3.Convert(targetposition);
    }

    public virtual void ResetBody()
    {
        targetposition = initialPosition;
        targetvelocity = initialVelocity;
        acceleration = Vec3.zero;
        targetnetForce = Vec3.zero;
        transform.position = Vec3.Convert(initialPosition);
    }
}
