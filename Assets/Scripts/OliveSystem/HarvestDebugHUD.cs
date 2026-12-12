using UnityEngine;

// =====================================================================
//  HarvestDebugHUD.cs — HUD de depuración para Test_Nicolas
// ---------------------------------------------------------------------
//  Muestra en pantalla (con OnGUI, sin Canvas) la herramienta, el olivo
//  cercano, su stock, el cooldown de la vara y el progreso de recolección.
//  Hace de "indicador de interacción" mientras Andrés no tenga su HUD.
//  Solo LEE datos (regla de UI: nunca modifica variables de otros).
// =====================================================================

/// <summary>Panel de texto con el estado de la recolección.</summary>
public class HarvestDebugHUD : MonoBehaviour
{
    [Tooltip("Sistema de recolección a mostrar. Si está vacío se busca en este objeto.")]
    [SerializeField] private HarvestSystem harvestSystem;

    private const float PanelWidth = 320f;
    private const float PanelHeight = 190f;
    private const float Margin = 10f;

    private TreeRegrowth targetRegrowth; // Regeneración del árbol al alcance (cacheada)
    private GUIStyle labelStyle;

    private void Awake()
    {
        if (harvestSystem == null)
        {
            harvestSystem = GetComponent<HarvestSystem>();
        }
    }

    private void OnEnable()
    {
        if (harvestSystem != null)
        {
            harvestSystem.OnTargetTreeChanged += HandleTargetTreeChanged;
        }
    }

    private void OnDisable()
    {
        if (harvestSystem != null)
        {
            harvestSystem.OnTargetTreeChanged -= HandleTargetTreeChanged;
        }
    }

    // Guardamos el TreeRegrowth al cambiar de árbol para no buscarlo cada frame.
    private void HandleTargetTreeChanged(OliveTree tree)
    {
        targetRegrowth = tree != null ? tree.GetComponent<TreeRegrowth>() : null;
    }

    private void OnGUI()
    {
        if (harvestSystem == null)
        {
            return;
        }

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        }

        GUILayout.BeginArea(new Rect(Margin, Margin, PanelWidth, PanelHeight), GUI.skin.box);

        string stickState = harvestSystem.IsStickUnlocked ? "" : " <color=grey>(vara bloqueada)</color>";
        GUILayout.Label($"<b>Herramienta:</b> {harvestSystem.CurrentTool}{stickState}", labelStyle);
        GUILayout.Label($"<b>Aceitunas recogidas:</b> {harvestSystem.TotalOlivesCollected}", labelStyle);

        DrawTargetTreeInfo();

        GUILayout.FlexibleSpace();
        GUILayout.Label("<size=11>Clic izq: recolectar · 1/2: manos/vara</size>", labelStyle);

        GUILayout.EndArea();
    }

    /// <summary>Información del olivo al alcance o aviso de que no hay ninguno.</summary>
    private void DrawTargetTreeInfo()
    {
        OliveTree tree = harvestSystem.TargetTree;
        if (tree == null)
        {
            GUILayout.Label("<color=grey>Acércate a un olivo...</color>", labelStyle);
            return;
        }

        GUILayout.Label($"<b>Olivo:</b> {tree.name}  ({tree.GetAvailableOlives()}/{tree.MaxOlives})", labelStyle);

        if (targetRegrowth != null && !tree.IsFull)
        {
            GUILayout.Label($"Regeneración: {targetRegrowth.Progress01 * 100f:0}%", labelStyle);
        }

        // "Indicador de interacción" según la herramienta (GDD 4.2 / 4.3).
        if (harvestSystem.CurrentTool == ToolType.Hands)
        {
            int progress = Mathf.RoundToInt(harvestSystem.HandHarvestProgress * 100f);
            GUILayout.Label($"<color=yellow>[Mantén clic izq.] Recolectar a mano: {progress}%</color>", labelStyle);
        }
        else if (harvestSystem.CurrentTool == ToolType.Stick)
        {
            float cooldown = tree.GetStickCooldownRemaining();
            string text = cooldown > 0f ? $"Vara recargando: {cooldown:0.0}s" : "[Clic izq.] ¡Golpear con la vara!";
            GUILayout.Label($"<color=yellow>{text}</color>", labelStyle);
        }
    }
}
