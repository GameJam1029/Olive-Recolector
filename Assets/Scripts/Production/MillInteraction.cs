using UnityEngine;

// Al interactuar, recoge el aceite listo y deposita las aceitunas (Ricardo).
// Comprueba la distancia respecto a los límites reales del edificio (no solo al pivote).
public class MillInteraction : MonoBehaviour
{
    [SerializeField] private OilMill mill;
    [SerializeField] private Transform player;
    [SerializeField, Min(0.5f)] private float interactionDistance = 5f;

    private Renderer[] buildingRenderers;

    public OilMill Mill => mill;
    public bool PlayerInRange { get; private set; }

    /// <summary>Conecta referencias en ejecución (usado por el integrador de SampleScene).</summary>
    public void Configure(OilMill oilMill, Transform playerTransform, float distance)
    {
        mill = oilMill;
        player = playerTransform;
        interactionDistance = Mathf.Max(0.5f, distance);
        buildingRenderers = GetComponentsInChildren<Renderer>();
    }

    private void Awake()
    {
        buildingRenderers = GetComponentsInChildren<Renderer>();
    }

    private void Update()
    {
        if (player == null)
        {
            PlayerInRange = false;
            return;
        }

        // Si el edificio tiene malla, medimos desde el punto más cercano de sus paredes/interior.
        if (buildingRenderers != null && buildingRenderers.Length > 0)
        {
            Bounds bounds = buildingRenderers[0].bounds;
            for (int i = 1; i < buildingRenderers.Length; i++)
            {
                bounds.Encapsulate(buildingRenderers[i].bounds);
            }

            Vector3 closest = bounds.ClosestPoint(player.position);
            Vector3 diff = player.position - closest;
            diff.y = 0f;
            PlayerInRange = diff.magnitude <= interactionDistance;
            return;
        }

        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        PlayerInRange = offset.magnitude <= interactionDistance;
    }

    public void OnPlayerInteract(Inventory inventory)
    {
        if (inventory == null || mill == null) return;

        int oilCollected = mill.CollectOil(inventory);
        int olivesDeposited = mill.DepositAllOlives(inventory);

        if (oilCollected > 0 || olivesDeposited > 0)
        {
            Debug.Log($"[Almazara] Depositadas: {olivesDeposited} aceitunas | Recogido: {oilCollected} aceite.");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
