using UnityEngine;

// =====================================================================
//  TreeRegrowth.cs — Regeneración periódica de aceitunas
// ---------------------------------------------------------------------
//  Cada "regrowInterval" segundos añade "olivesPerRegrow" aceitunas al
//  árbol llamando a OliveTree.RegrowOlives(). No toca el stock
//  directamente: respeta que OliveTree sea el único dueño del dato.
// =====================================================================

/// <summary>Hace que el olivo recupere aceitunas con el tiempo.</summary>
[RequireComponent(typeof(OliveTree))]
public class TreeRegrowth : MonoBehaviour
{
    [Tooltip("Segundos entre cada regeneración.")]
    [SerializeField, Min(0.1f)] private float regrowInterval = 10f;

    [Tooltip("Aceitunas que se recuperan en cada regeneración.")]
    [SerializeField, Min(1)] private int olivesPerRegrow = 3;

    private OliveTree tree;
    private float timer; // Tiempo acumulado desde la última regeneración

    /// <summary>Progreso hasta la próxima regeneración (0 a 1). Útil para una barra de UI.</summary>
    public float Progress01 => timer / regrowInterval;

    private void Awake()
    {
        tree = GetComponent<OliveTree>();
    }

    private void Update()
    {
        // Si el árbol está lleno no tiene sentido contar: reiniciamos el temporizador.
        if (tree.IsFull)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer >= regrowInterval)
        {
            timer -= regrowInterval;
            tree.RegrowOlives(olivesPerRegrow);
        }
    }

    /// <summary>Cambia la velocidad de regeneración (por si se añade una mejora).</summary>
    public void SetRegrowInterval(float seconds)
    {
        regrowInterval = Mathf.Max(0.1f, seconds);
    }
}
