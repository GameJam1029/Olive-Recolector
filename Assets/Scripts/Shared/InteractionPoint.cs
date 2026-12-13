using UnityEngine;

// =====================================================================
//  InteractionPoint.cs — Punto/objeto de interacción (Molino / Barriles / Tienda)
// ---------------------------------------------------------------------
//  Funciona de dos formas:
//    1. En un GameObject vacío: radio alrededor de su posición.
//    2. En un objeto 3D entero (con Collider/Renderer, p. ej. el molino
//       entero o cada barril): mide la distancia a cualquier parte del
//       objeto (ClosestPoint) y también se activa al mirarlo con la cámara.
//
//  Puedes poner tantos InteractionPoint del mismo tipo como quieras
//  (por ejemplo, uno en cada barril de la almazara).
// =====================================================================

public enum InteractionPointType
{
    MillDeposit, // Molino: depositar aceitunas y ver producción
    MillBarrels, // Barriles: recoger el aceite ya producido
    ShopCounter  // Mostrador de la tienda: vender aceite y comprar mejoras
}

/// <summary>Zona u objeto interactuable (Molino, Barriles o Mostrador de Tienda).</summary>
public class InteractionPoint : MonoBehaviour
{
    [SerializeField] private InteractionPointType pointType;
    [SerializeField, Min(0.5f)] private float interactionRadius = 3.5f;

    [Tooltip("Si está activo y este objeto tiene Renderer/Collider, la distancia se mide a cualquier parte del objeto entero.")]
    [SerializeField] private bool useObjectBounds = true;

    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;

    public InteractionPointType PointType => pointType;
    public float InteractionRadius => interactionRadius;

    private void Awake()
    {
        CacheBoundsSources();
    }

    public void Configure(InteractionPointType type, float radius, bool useWholeObject = true)
    {
        pointType = type;
        interactionRadius = Mathf.Max(0.5f, radius);
        useObjectBounds = useWholeObject;
        CacheBoundsSources();
    }

    private void CacheBoundsSources()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>();
        cachedColliders = GetComponentsInChildren<Collider>();
    }

    /// <summary>Distancia horizontal desde el jugador al punto más cercano de este objeto.</summary>
    public float GetHorizontalDistance(Transform player)
    {
        if (player == null) return float.MaxValue;

        Vector3 targetPoint = transform.position;
        if (useObjectBounds && TryGetWorldBounds(out Bounds bounds))
        {
            targetPoint = bounds.ClosestPoint(player.position);
        }

        Vector3 diff = player.position - targetPoint;
        diff.y = 0f;
        return diff.magnitude;
    }

    /// <summary>Comprueba si el jugador está dentro del radio de interacción de este objeto.</summary>
    public bool IsPlayerInRange(Transform player)
    {
        return GetHorizontalDistance(player) <= interactionRadius;
    }

    private bool TryGetWorldBounds(out Bounds combined)
    {
        if (cachedColliders != null && cachedColliders.Length > 0)
        {
            combined = cachedColliders[0].bounds;
            for (int i = 1; i < cachedColliders.Length; i++)
                if (cachedColliders[i] != null) combined.Encapsulate(cachedColliders[i].bounds);
            return true;
        }

        if (cachedRenderers != null && cachedRenderers.Length > 0)
        {
            combined = cachedRenderers[0].bounds;
            for (int i = 1; i < cachedRenderers.Length; i++)
                if (cachedRenderers[i] != null) combined.Encapsulate(cachedRenderers[i].bounds);
            return true;
        }

        combined = default;
        return false;
    }

    private void OnDrawGizmos()
    {
        switch (pointType)
        {
            case InteractionPointType.MillDeposit: Gizmos.color = Color.yellow; break;
            case InteractionPointType.MillBarrels: Gizmos.color = Color.cyan; break;
            case InteractionPointType.ShopCounter: Gizmos.color = Color.green; break;
        }
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
    }
}
