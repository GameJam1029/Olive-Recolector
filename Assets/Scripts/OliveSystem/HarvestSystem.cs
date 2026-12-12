using System;
using UnityEngine;
using UnityEngine.InputSystem;

// =====================================================================
//  HarvestSystem.cs — Recolección desde el jugador (dueño: NICOLÁS)
// ---------------------------------------------------------------------
//  Se conecta al Player de Fernando sin modificar sus scripts:
//    - Escucha CameraPlayer (seeEvent / unSeeEvent) para detectar el olivo
//      que mira el jugador, con respaldo por proximidad junto al tronco.
//    - Guarda las aceitunas directamente en el Inventory de Fernando.
//
//  Controles: Clic izq. = recolectar · 1 = manos · 2 = vara
// =====================================================================

/// <summary>Permite al jugador recolectar aceitunas de los olivos directamente al inventario.</summary>
public class HarvestSystem : MonoBehaviour
{
    private const int MaxDetectedColliders = 64;

    // ───────────── CONFIGURACIÓN (Inspector) ─────────────

    [Header("Integración con Fernando")]
    [Tooltip("Cámara con raycast de Fernando. Si apunta a un olivo, tiene prioridad.")]
    [SerializeField] private CameraPlayer cameraPlayer;

    [Tooltip("Inventario real de Fernando (Inventory.cs).")]
    [SerializeField] private Inventory fernandoInventory;

    [Tooltip("ItemData de la aceituna para guardarla en Inventory.")]
    [SerializeField] private ItemData oliveItemData;

    [Header("Detección por proximidad (respaldo)")]
    [Tooltip("Radio de búsqueda si no estás mirando directamente al tronco.")]
    [SerializeField, Min(0.1f)] private float treeDetectionRadius = 6f;

    [Tooltip("Capas en las que buscar olivos por proximidad.")]
    [SerializeField] private LayerMask detectionLayers = ~0;

    [Header("Herramientas")]
    [Tooltip("Herramienta con la que empieza el jugador.")]
    [SerializeField] private ToolType startingTool = ToolType.Hands;

    [Tooltip("¿Está la vara desbloqueada?")]
    [SerializeField] private bool stickUnlocked = false;

    [Tooltip("Segundos que hay que mantener el clic para recolectar a mano.")]
    [SerializeField, Min(0.1f)] private float handHarvestDuration = 1.5f;

    [Header("Controles")]
    [SerializeField] private Key handsToolKey = Key.Digit1;
    [SerializeField] private Key stickToolKey = Key.Digit2;

    // ───────────── EVENTOS (para HUD / sonidos / animaciones) ─────────────

    public event Action<OliveTree> OnTargetTreeChanged;
    public event Action<ToolType> OnToolChanged;
    public event Action<int> OnOlivesCollected;

    // ───────────── ESTADO INTERNO ─────────────

    private readonly Collider[] overlapBuffer = new Collider[MaxDetectedColliders];
    private ToolType currentTool;
    private OliveTree cameraTargetTree;        // Olivo que está mirando CameraPlayer (prioridad)
    private OliveTree targetTree;              // Olivo activo (cámara o proximidad)
    private float handHarvestTimer;            // Tiempo que llevamos manteniendo el clic
    private float harvestSpeedMultiplier = 1f; // >1 = recolección más rápida (mejoras)

    // ───────────── PROPIEDADES DE SOLO LECTURA ─────────────

    public ToolType CurrentTool => currentTool;
    public OliveTree TargetTree => targetTree;
    public bool IsStickUnlocked => stickUnlocked;
    public float HandHarvestProgress => handHarvestTimer / GetEffectiveHandDuration();
    public int TotalOlivesCollected { get; private set; }

    // ───────────── CICLO DE VIDA ─────────────

    private void Awake()
    {
        if (fernandoInventory == null)
        {
            fernandoInventory = GetComponent<Inventory>();
        }

        if (cameraPlayer == null)
        {
            Player fernandoPlayer = GetComponent<Player>();
            cameraPlayer = fernandoPlayer != null
                ? fernandoPlayer.cameraPlayer
                : GetComponentInChildren<CameraPlayer>();
        }

        currentTool = (startingTool == ToolType.Stick && !stickUnlocked) ? ToolType.Hands : startingTool;
    }

    private void OnEnable()
    {
        if (cameraPlayer != null)
        {
            cameraPlayer.seeEvent += HandleCameraSee;
            cameraPlayer.unSeeEvent += HandleCameraUnsee;
        }
    }

    private void OnDisable()
    {
        if (cameraPlayer != null)
        {
            cameraPlayer.seeEvent -= HandleCameraSee;
            cameraPlayer.unSeeEvent -= HandleCameraUnsee;
        }
    }

    private void Update()
    {
        // Prioridad: el olivo que mira CameraPlayer; si no mira ninguno, el más cercano.
        SetTargetTree(cameraTargetTree != null ? cameraTargetTree : FindClosestTree());

        HandleToolSwitchInput();
        HandleToolUseInput();
    }

    // ───────────── API PÚBLICA ─────────────

    /// <summary>Desbloquea la vara (lo llamará la tienda al comprar StickUnlock).</summary>
    public void UnlockStick()
    {
        stickUnlocked = true;
        Debug.Log("[HarvestSystem] ¡Vara desbloqueada!");
    }

    /// <summary>Equipa una herramienta. Devuelve false si no está disponible.</summary>
    public bool SetTool(ToolType tool)
    {
        if (tool == ToolType.Stick && !stickUnlocked)
        {
            Debug.Log("[HarvestSystem] La vara aún no está desbloqueada.");
            return false;
        }

        if (tool == ToolType.Mechanical)
        {
            Debug.Log("[HarvestSystem] La recolección mecánica no está implementada (opcional).");
            return false;
        }

        if (tool != currentTool)
        {
            currentTool = tool;
            handHarvestTimer = 0f;
            OnToolChanged?.Invoke(currentTool);
        }
        return true;
    }

    /// <summary>Multiplicador de velocidad de recolección a mano (1 = normal, 2 = doble de rápido).</summary>
    public void SetHarvestSpeedMultiplier(float multiplier)
    {
        harvestSpeedMultiplier = Mathf.Max(0.1f, multiplier);
    }

    /// <summary>Conecta en ejecución con los componentes de Fernando (usado por OliveSystemAutoBootstrap).</summary>
    public void ConfigureIntegration(
        CameraPlayer camera,
        Inventory inventory,
        ItemData oliveItem,
        bool unlockStick,
        float detectionRadius)
    {
        if (cameraPlayer != camera)
        {
            if (isActiveAndEnabled && cameraPlayer != null)
            {
                cameraPlayer.seeEvent -= HandleCameraSee;
                cameraPlayer.unSeeEvent -= HandleCameraUnsee;
            }

            cameraPlayer = camera;

            if (isActiveAndEnabled && cameraPlayer != null)
            {
                cameraPlayer.seeEvent += HandleCameraSee;
                cameraPlayer.unSeeEvent += HandleCameraUnsee;
            }
        }

        fernandoInventory = inventory;
        oliveItemData = oliveItem;
        stickUnlocked = unlockStick;
        treeDetectionRadius = Mathf.Max(0.1f, detectionRadius);
    }

    // ───────────── DETECCIÓN ─────────────

    private void HandleCameraSee(GameObject seenObject)
    {
        cameraTargetTree = seenObject != null ? seenObject.GetComponentInParent<OliveTree>() : null;
    }

    private void HandleCameraUnsee()
    {
        cameraTargetTree = null;
    }

    private void SetTargetTree(OliveTree newTree)
    {
        if (newTree == targetTree)
        {
            return;
        }

        targetTree = newTree;
        handHarvestTimer = 0f;
        OnTargetTreeChanged?.Invoke(targetTree);
    }

    private OliveTree FindClosestTree()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
            transform.position, treeDetectionRadius, overlapBuffer, detectionLayers, QueryTriggerInteraction.Collide);

        OliveTree closest = null;
        float closestSqrDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            OliveTree tree = overlapBuffer[i].GetComponentInParent<OliveTree>();
            if (tree == null)
            {
                continue;
            }

            float sqrDistance = (tree.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance < closestSqrDistance)
            {
                closestSqrDistance = sqrDistance;
                closest = tree;
            }
        }
        return closest;
    }

    // ───────────── INPUT Y RECOLECCIÓN ─────────────

    private void HandleToolSwitchInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard[handsToolKey].wasPressedThisFrame)
        {
            SetTool(ToolType.Hands);
        }
        else if (keyboard[stickToolKey].wasPressedThisFrame)
        {
            SetTool(ToolType.Stick);
        }
    }

    private void HandleToolUseInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || targetTree == null)
        {
            handHarvestTimer = 0f;
            return;
        }

        switch (currentTool)
        {
            case ToolType.Hands:
                UpdateHandHarvest(mouse.leftButton.isPressed);
                break;

            case ToolType.Stick:
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    int harvested = targetTree.HitWithStick(fernandoInventory, oliveItemData);
                    RegisterHarvest(harvested);
                }
                break;
        }
    }

    private void UpdateHandHarvest(bool isHolding)
    {
        if (!isHolding || targetTree.IsEmpty)
        {
            handHarvestTimer = 0f;
            return;
        }

        handHarvestTimer += Time.deltaTime;
        if (handHarvestTimer >= GetEffectiveHandDuration())
        {
            handHarvestTimer = 0f;
            int harvested = targetTree.HarvestByHand(fernandoInventory, oliveItemData);
            RegisterHarvest(harvested);
        }
    }

    private void RegisterHarvest(int harvested)
    {
        if (harvested <= 0)
        {
            return;
        }

        TotalOlivesCollected += harvested;
        OnOlivesCollected?.Invoke(harvested);
    }

    private float GetEffectiveHandDuration()
    {
        return handHarvestDuration / harvestSpeedMultiplier;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, treeDetectionRadius);
    }
}
