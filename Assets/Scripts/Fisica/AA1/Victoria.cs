using UnityEngine;

public class Victoria : MonoBehaviour
{
    [Header("Efecto de victoria")]
    [Tooltip("Prefab de un sistema de partículas (confeti). Opcional: si lo dejas vacío se crea uno automáticamente.")]
    public ParticleSystem confetiPrefab;

    [Tooltip("Tag de la esfera")]
    public string tagEsfera = "Player";

    [Tooltip("Qué tan 'hacia arriba' debe ser el contacto (0.5 = bastante tolerante, 0.9 = muy estricto)")]
    [Range(0f, 1f)]
    public float umbralSuperior = 0.5f;

    private bool yaGanaste = false;

    private void OnCollisionEnter(Collision collision)
    {
        if (yaGanaste) return;
        if (!collision.gameObject.CompareTag(tagEsfera)) return;

        foreach (ContactPoint contacto in collision.contacts)
        {
            // La normal apunta de la esfera hacia el cubo, así que la invertimos
            if (Vector3.Dot(-contacto.normal, transform.up) > umbralSuperior)
            {
                Ganar(collision.gameObject, contacto.point);
                return;
            }
        }
        Debug.Log("Colisión con: " + collision.gameObject.name + " | tag: " + collision.gameObject.tag);
    }

    private void Ganar(GameObject esfera, Vector3 puntoContacto)
    {
        yaGanaste = true;

        // 1. Quitar la física a la esfera
        Rigidbody rb = esfera.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;      // En Unity 2022 o anterior usa: rb.velocity
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;                 // Deja de tener física
        }

        // 2. Lanzar confeti
        Vector3 posicionConfeti = esfera.transform.position + Vector3.up * 0.5f;

        if (confetiPrefab != null)
        {
            ParticleSystem confeti = Instantiate(confetiPrefab, posicionConfeti, Quaternion.identity);
            confeti.Play();
        }
        else
        {
            CrearConfetiAutomatico(posicionConfeti);
        }

        Debug.Log("¡Has ganado!");
    }

    // Crea un confeti sencillo por código si no asignas ningún prefab
    private void CrearConfetiAutomatico(Vector3 posicion)
    {
        GameObject obj = new GameObject("Confeti");
        obj.transform.position = posicion;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default"));

        var main = ps.main;
        main.startLifetime = 2.5f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.gravityModifier = 1f;
        main.loop = false;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.2f, 0.2f),
            new Color(0.2f, 0.6f, 1f));
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 150)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.rotation = new Vector3(-90f, 0f, 0f); // Hacia arriba

        // Colores del confeti a lo largo de su vida
        var colorLife = ps.colorOverLifetime;
        colorLife.enabled = true;
        UnityEngine.Gradient grad = new UnityEngine.Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
        new GradientColorKey(Color.yellow, 0f),
        new GradientColorKey(Color.magenta, 0.5f),
        new GradientColorKey(Color.cyan, 1f)
            },
            new GradientAlphaKey[] {
        new GradientAlphaKey(1f, 0f),
        new GradientAlphaKey(1f, 0.7f),
        new GradientAlphaKey(0f, 1f)
            });
        colorLife.color = new ParticleSystem.MinMaxGradient(grad);

        ps.Play();
        Destroy(obj, 5f);
    }
}