using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// =====================================================================
//  GameLoopController.cs — Bucle completo, Hotbar (4 huecos) y HUD
// ---------------------------------------------------------------------
//  - Hotbar de hasta 4 herramientas:
//      [1] Manos (siempre disponible)
//      [2] Vara de Madera   (40 €)
//      [3] Rastrillo        (60 €)
//      [4] Vareador Metal   (90 €)
//    Alternables con teclas 1, 2, 3, 4 o con la rueda del ratón.
//  - HUD espacioso y armónico con iconos PNG (RenderBotella.png y listo
//    para RenderAceituna.png en Assets/Arts/Tools/RenderAceituna.png).
//  - Paneles separados para Molino, Barriles, Tienda y Pausa.
// =====================================================================

/// <summary>Controla la hotbar de 4 herramientas, el HUD de videojuego y los paneles.</summary>
public class GameLoopController : MonoBehaviour
{
    private enum ActivePanel { None, MillDeposit, MillBarrels, Shop, Pause }

    private const int MaxToolSlots = 4;

    private struct ToolSlot
    {
        public string label;
        public ItemData item;      // null en el hueco 0 (Manos)
        public Texture2D icon;
        public ToolType harvestMode;
    }

    // ───────────── REFERENCIAS ─────────────

    private Inventory inventory;
    private HarvestSystem harvestSystem;
    private CameraPlayer cameraPlayer;
    private PivotCamera pivotCamera;
    private Transform cameraTransform;
    private MoneyManager moneyManager;
    private OilMill oilMill;
    private SellZone sellZone;
    private Shop shop;
    private List<InteractionPoint> interactionPoints = new List<InteractionPoint>();
    private InteractionPoint lookedInteractionPoint;

    // Mejoras de la tienda
    private ItemData stickToolItem;
    private ItemData rakeToolItem;
    private ItemData metalStickToolItem;
    private ItemData millUpgradeItem;

    // Iconos PNG
    private Texture2D handIcon;
    private Texture2D stickIcon;
    private Texture2D rakeIcon;
    private Texture2D metalStickIcon;
    private Texture2D bottleIcon;
    private Texture2D oliveIcon;

    // Hotbar de 4 huecos (índice 0..3 -> teclas 1..4)
    private readonly ToolSlot[] hotbarSlots = new ToolSlot[MaxToolSlots];
    private int selectedSlotIndex;

    // Soporte de herramienta 3D en mano
    private Transform toolHolder;
    private GameObject currentToolVisual;
    private float swingTimer;
    private static readonly Vector3 ToolRestLocalPos = new Vector3(0.55f, -0.45f, 1.15f);
    private static readonly Quaternion ToolRestLocalRot = Quaternion.Euler(15f, -20f, 10f);

    // ───────────── ESTADO DE INTERFAZ Y ESTILOS ─────────────

    private ActivePanel activePanel = ActivePanel.None;
    private TreeRegrowth targetTreeRegrowth;

    private Texture2D darkPanelTex;
    private Texture2D slotNormalTex;
    private Texture2D slotSelectedTex;
    private Texture2D slotLockedTex;
    private Texture2D oliveBadgeTex;
    private Texture2D barFillTex;
    private Texture2D barBgTex;
    private Texture2D btnPrimaryTex;
    private Texture2D btnSecondaryTex;
    private Texture2D btnDangerTex;
    private Texture2D btnHoverTex;

    private GUIStyle panelStyle;
    private GUIStyle labelStyle;
    private GUIStyle valueStyle;
    private GUIStyle titleStyle;
    private GUIStyle promptStyle;
    private GUIStyle slotTextStyle;
    private GUIStyle slotKeyStyle;
    private GUIStyle controlsHintStyle;
    private GUIStyle primaryButtonStyle;
    private GUIStyle secondaryButtonStyle;
    private GUIStyle dangerButtonStyle;

    public void Configure(
        Inventory playerInventory,
        HarvestSystem harvest,
        CameraPlayer camPlayer,
        PivotCamera cameraPivot,
        Transform camTransform,
        MoneyManager money,
        OilMill mill,
        SellZone sell,
        Shop shopSystem,
        List<InteractionPoint> points,
        ItemData stickItem,
        ItemData rakeItem,
        ItemData metalStickItem,
        ItemData millItem,
        Texture2D handTex,
        Texture2D stickTex,
        Texture2D rakeTex,
        Texture2D metalStickTex,
        Texture2D bottleTex,
        Texture2D oliveTex)
    {
        if (harvestSystem != null)
            harvestSystem.OnTargetTreeChanged -= HandleTargetTreeChanged;
        if (cameraPlayer != null)
        {
            cameraPlayer.seeEvent -= HandleCameraSee;
            cameraPlayer.unSeeEvent -= HandleCameraUnsee;
        }

        inventory = playerInventory;
        harvestSystem = harvest;
        cameraPlayer = camPlayer;
        pivotCamera = cameraPivot;
        cameraTransform = camTransform;
        moneyManager = money;
        oilMill = mill;
        sellZone = sell;
        shop = shopSystem;
        interactionPoints = points ?? new List<InteractionPoint>();

        stickToolItem = stickItem;
        rakeToolItem = rakeItem;
        metalStickToolItem = metalStickItem;
        millUpgradeItem = millItem;

        handIcon = handTex;
        stickIcon = stickTex;
        rakeIcon = rakeTex;
        metalStickIcon = metalStickTex;
        bottleIcon = bottleTex;
        oliveIcon = oliveTex;

        // Definimos los 4 huecos de la hotbar con sus iconos PNG reales.
        hotbarSlots[0] = new ToolSlot { label = "Manos", item = null, icon = handIcon, harvestMode = ToolType.Hands };
        hotbarSlots[1] = new ToolSlot { label = "Vara", item = stickToolItem, icon = stickIcon, harvestMode = ToolType.Stick };
        hotbarSlots[2] = new ToolSlot { label = "Rastrillo", item = rakeToolItem, icon = rakeIcon, harvestMode = ToolType.Stick };
        hotbarSlots[3] = new ToolSlot { label = "Vareador", item = metalStickToolItem, icon = metalStickIcon, harvestMode = ToolType.Stick };

        EnsureToolHolder();
        SelectHotbarSlot(0);

        if (harvestSystem != null)
            harvestSystem.OnTargetTreeChanged += HandleTargetTreeChanged;
        if (cameraPlayer != null)
        {
            cameraPlayer.seeEvent += HandleCameraSee;
            cameraPlayer.unSeeEvent += HandleCameraUnsee;
        }
    }

    private void OnDisable()
    {
        if (harvestSystem != null)
            harvestSystem.OnTargetTreeChanged -= HandleTargetTreeChanged;
        if (cameraPlayer != null)
        {
            cameraPlayer.seeEvent -= HandleCameraSee;
            cameraPlayer.unSeeEvent -= HandleCameraUnsee;
        }
    }

    private void HandleTargetTreeChanged(OliveTree tree)
    {
        targetTreeRegrowth = tree != null ? tree.GetComponent<TreeRegrowth>() : null;
    }

    private void HandleCameraSee(GameObject seenObj)
    {
        lookedInteractionPoint = seenObj != null ? seenObj.GetComponentInParent<InteractionPoint>() : null;
    }

    private void HandleCameraUnsee()
    {
        lookedInteractionPoint = null;
    }

    private void Update()
    {
        if (MainMenuController.IsMenuOpen) return;

        UpdateToolSwingAnimation();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Esc: cierra panel abierto o alterna Pausa.
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (activePanel != ActivePanel.None && activePanel != ActivePanel.Pause)
                SetActivePanel(ActivePanel.None);
            else
                SetActivePanel(activePanel == ActivePanel.Pause ? ActivePanel.None : ActivePanel.Pause);
            return;
        }

        if (activePanel == ActivePanel.Pause) return;

        // Tecla E: abrir o cerrar el panel de Molino / Barriles / Tienda.
        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (activePanel != ActivePanel.None)
            {
                SetActivePanel(ActivePanel.None);
                return;
            }

            InteractionPoint nearby = GetClosestActivePoint();
            if (nearby != null)
            {
                switch (nearby.PointType)
                {
                    case InteractionPointType.MillDeposit: SetActivePanel(ActivePanel.MillDeposit); break;
                    case InteractionPointType.MillBarrels: SetActivePanel(ActivePanel.MillBarrels); break;
                    case InteractionPointType.ShopCounter: SetActivePanel(ActivePanel.Shop); break;
                }
                return;
            }
        }

        if (activePanel != ActivePanel.None) return;

        // Cambio de herramienta con teclas 1, 2, 3, 4.
        if (keyboard.digit1Key.wasPressedThisFrame) SelectHotbarSlot(0);
        else if (keyboard.digit2Key.wasPressedThisFrame) SelectHotbarSlot(1);
        else if (keyboard.digit3Key.wasPressedThisFrame) SelectHotbarSlot(2);
        else if (keyboard.digit4Key.wasPressedThisFrame) SelectHotbarSlot(3);

        // También permite alternar entre herramientas desbloqueadas con la rueda del ratón.
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (scrollY > 0.1f) CycleHotbarSlot(-1);
            else if (scrollY < -0.1f) CycleHotbarSlot(1);

            if (mouse.leftButton.wasPressedThisFrame && selectedSlotIndex > 0)
            {
                swingTimer = 0.25f;
            }
        }
    }

    // ───────────── HOTBAR DE 4 HERRAMIENTAS ─────────────

    private bool IsSlotUnlocked(int index)
    {
        if (index < 0 || index >= MaxToolSlots) return false;
        if (index == 0) return true; // Manos siempre disponibles
        return inventory != null && inventory.HasTool(hotbarSlots[index].item);
    }

    private void SelectHotbarSlot(int index)
    {
        if (!IsSlotUnlocked(index)) return;

        selectedSlotIndex = index;
        ToolSlot slot = hotbarSlots[index];

        if (harvestSystem != null)
        {
            if (slot.harvestMode == ToolType.Stick) harvestSystem.UnlockStick();
            harvestSystem.SetTool(slot.harvestMode);
        }

        RefreshEquippedToolVisual();
    }

    private void CycleHotbarSlot(int direction)
    {
        for (int step = 1; step <= MaxToolSlots; step++)
        {
            int next = (selectedSlotIndex + direction * step + MaxToolSlots) % MaxToolSlots;
            if (IsSlotUnlocked(next))
            {
                SelectHotbarSlot(next);
                return;
            }
        }
    }

    // ───────────── HERRAMIENTA 3D EN MANO ─────────────

    private void EnsureToolHolder()
    {
        if (toolHolder != null || cameraTransform == null) return;

        GameObject holderObj = new GameObject("EquippedToolHolder");
        toolHolder = holderObj.transform;
        toolHolder.SetParent(cameraTransform, false);
        toolHolder.localPosition = ToolRestLocalPos;
        toolHolder.localRotation = ToolRestLocalRot;
    }

    private void RefreshEquippedToolVisual()
    {
        if (currentToolVisual != null)
        {
            Destroy(currentToolVisual);
            currentToolVisual = null;
        }

        if (toolHolder == null || selectedSlotIndex <= 0) return;

        ItemData item = hotbarSlots[selectedSlotIndex].item;
        if (item == null || item.prefab == null) return;

        currentToolVisual = Instantiate(item.prefab, toolHolder, false);
        currentToolVisual.transform.localPosition = Vector3.zero;
        currentToolVisual.transform.localRotation = Quaternion.identity;
    }

    private void UpdateToolSwingAnimation()
    {
        if (toolHolder == null) return;

        if (swingTimer > 0f)
        {
            swingTimer = Mathf.Max(0f, swingTimer - Time.deltaTime);
            float t = Mathf.Sin((swingTimer / 0.25f) * Mathf.PI);
            toolHolder.localRotation = ToolRestLocalRot * Quaternion.Euler(45f * t, 0f, -15f * t);
        }
        else
        {
            toolHolder.localRotation = ToolRestLocalRot;
        }
    }

    // ───────────── INTERACCIÓN Y PANELES ─────────────

    private InteractionPoint GetClosestActivePoint()
    {
        if (lookedInteractionPoint != null && lookedInteractionPoint.IsPlayerInRange(transform))
            return lookedInteractionPoint;

        InteractionPoint best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < interactionPoints.Count; i++)
        {
            InteractionPoint point = interactionPoints[i];
            if (point == null) continue;

            float dist = point.GetHorizontalDistance(transform);
            if (dist <= point.InteractionRadius && dist < bestDist)
            {
                bestDist = dist;
                best = point;
            }
        }
        return best;
    }

    private void SetActivePanel(ActivePanel panel)
    {
        activePanel = panel;
        Time.timeScale = activePanel == ActivePanel.Pause ? 0f : 1f;

        bool menuActive = activePanel != ActivePanel.None;
        Cursor.lockState = menuActive ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = menuActive;

        if (pivotCamera != null)
            pivotCamera.enabled = !menuActive;
    }

    // ───────────── COMPRA DE MEJORAS ─────────────

    private void TryBuyUpgrade(ItemData item)
    {
        if (shop == null || item == null) return;
        if (!shop.BuyTool(item)) return;

        if (item == stickToolItem)
        {
            SelectHotbarSlot(1);
        }
        else if (item == rakeToolItem)
        {
            if (inventory != null) inventory.maxCapacity += 20;
            SelectHotbarSlot(2);
        }
        else if (item == metalStickToolItem)
        {
            if (harvestSystem != null) harvestSystem.SetHarvestSpeedMultiplier(2f);
            SelectHotbarSlot(3);
        }
        else if (item == millUpgradeItem && oilMill != null)
        {
            oilMill.Production.UpgradeProductionSpeed(2f);
        }
    }

    // ───────────── INTERFAZ DE VIDEOJUEGO (HUD + HOTBAR + VENTANAS) ─────────────

    private void OnGUI()
    {
        if (MainMenuController.IsMenuOpen) return;

        EnsureStyles();

        DrawTopLeftResourcesHUD();
        DrawTopRightTreeCard();
        DrawBottomHotbar();

        switch (activePanel)
        {
            case ActivePanel.MillDeposit: DrawMillDepositWindow(); break;
            case ActivePanel.MillBarrels: DrawMillBarrelsWindow(); break;
            case ActivePanel.Shop: DrawShopWindow(); break;
            case ActivePanel.Pause: DrawPauseWindow(); break;
            default: DrawBottomInteractBanner(); break;
        }
    }

    private void EnsureStyles()
    {
        if (darkPanelTex != null) return;

        darkPanelTex = MakeSolidTex(new Color(0.10f, 0.12f, 0.09f, 0.82f));
        slotNormalTex = MakeSolidTex(new Color(0.14f, 0.16f, 0.13f, 0.86f));
        slotSelectedTex = MakeSolidTex(new Color(0.45f, 0.36f, 0.10f, 0.94f));
        slotLockedTex = MakeSolidTex(new Color(0.08f, 0.09f, 0.08f, 0.60f));
        oliveBadgeTex = MakeSolidTex(new Color(0.48f, 0.62f, 0.18f, 1f));
        barFillTex = MakeSolidTex(new Color(0.58f, 0.76f, 0.22f, 1f));
        barBgTex = MakeSolidTex(new Color(0.05f, 0.06f, 0.05f, 0.85f));
        btnPrimaryTex = MakeSolidTex(new Color(0.24f, 0.36f, 0.14f, 0.98f));
        btnSecondaryTex = MakeSolidTex(new Color(0.30f, 0.22f, 0.14f, 0.98f));
        btnDangerTex = MakeSolidTex(new Color(0.42f, 0.19f, 0.15f, 0.98f));
        btnHoverTex = MakeSolidTex(new Color(0.66f, 0.56f, 0.16f, 1f));

        primaryButtonStyle = MakeThemedButtonStyle(btnPrimaryTex, btnHoverTex);
        secondaryButtonStyle = MakeThemedButtonStyle(btnSecondaryTex, btnHoverTex);
        dangerButtonStyle = MakeThemedButtonStyle(btnDangerTex, btnHoverTex);

        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = darkPanelTex },
            padding = new RectOffset(14, 14, 12, 12)
        };

        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        valueStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true, alignment = TextAnchor.MiddleLeft };
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, richText = true };

        promptStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = darkPanelTex, textColor = Color.white },
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            richText = true
        };

        slotTextStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerCenter,
            richText = true
        };

        slotKeyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            richText = true
        };

        controlsHintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter,
            richText = true
        };
    }

    private static Texture2D MakeSolidTex(Color color)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private static GUIStyle MakeThemedButtonStyle(Texture2D normalBg, Texture2D hoverBg)
    {
        Color warmCream = new Color(1f, 0.97f, 0.88f, 1f);
        return new GUIStyle(GUI.skin.button)
        {
            normal = { background = normalBg, textColor = warmCream },
            hover = { background = hoverBg, textColor = Color.white },
            active = { background = normalBg, textColor = warmCream },
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
    }

    /// <summary>Panel superior izquierdo compacto manteniendo tus imágenes grandes (164x164) sin márgenes sobrantes.</summary>
    private void DrawTopLeftResourcesHUD()
    {
        int money = moneyManager != null ? moneyManager.Money : 0;
        int olives = inventory != null ? inventory.GetQuantity("aceituna") : 0;
        int oil = inventory != null ? inventory.GetQuantity("botella_aceite") : 0;
        int used = inventory != null ? inventory.GetUsedCapacity() : 0;
        int cap = inventory != null ? Mathf.Max(1, inventory.maxCapacity) : 30;

        // Panel más pequeño y compacto (290x225).
        Rect panelRect = new Rect(18f, 18f, 290f, 225f);
        GUI.Box(panelRect, "", panelStyle);

        GUI.BeginGroup(panelRect);

        // 1. Dinero arriba
        GUI.Label(new Rect(16f, 10f, 258f, 32f), $"<color=#FFD700>{money:N0} €</color>", new GUIStyle(valueStyle) { fontSize = 26 });

        // 2. Fila Aceitunas (dibuja el PNG a 164x164 centrado sobre la fila sin desperdiciar espacio)
        const float iconDrawSize = 164f;
        const float iconCenterX = 56f;

        Rect oliveRect = new Rect(iconCenterX - iconDrawSize * 0.5f, 76f - iconDrawSize * 0.5f, iconDrawSize, iconDrawSize);
        GUI.DrawTexture(oliveRect, oliveIcon != null ? oliveIcon : oliveBadgeTex, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(106f, 58f, 175f, 36f), $"<b>{olives}</b>  <color=#C8D6A8>Aceitunas</color>", new GUIStyle(valueStyle) { fontSize = 21 });

        // 3. Fila Aceite (subida más arriba para quedar pegada y alineada justo debajo de las aceitunas)
        Rect bottleRect = new Rect(iconCenterX - iconDrawSize * 0.5f, 134f - iconDrawSize * 0.5f, iconDrawSize, iconDrawSize);
        if (bottleIcon != null)
            GUI.DrawTexture(bottleRect, bottleIcon, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(106f, 118f, 175f, 36f), $"<b>{oil}</b>  <color=#F0E09A>Aceite</color>", new GUIStyle(valueStyle) { fontSize = 21 });

        // 4. Barra de capacidad de cesta abajo
        GUI.Label(new Rect(16f, 174f, 258f, 20f), $"<size=13><color=#CCCCCC>Cesta:</color> <b>{used} / {cap}</b></size>", labelStyle);
        Rect barBg = new Rect(16f, 198f, 258f, 12f);
        GUI.DrawTexture(barBg, barBgTex);
        float fillPct = Mathf.Clamp01((float)used / cap);
        if (fillPct > 0.001f)
            GUI.DrawTexture(new Rect(barBg.x + 1f, barBg.y + 1f, (barBg.width - 2f) * fillPct, barBg.height - 2f), barFillTex);

        GUI.EndGroup();
    }

    /// <summary>Tarjeta superior derecha: solo visible al mirar o estar junto a un olivo.</summary>
    private void DrawTopRightTreeCard()
    {
        OliveTree tree = harvestSystem != null ? harvestSystem.TargetTree : null;
        if (tree == null) return;

        float w = 270f, h = 115f;
        GUILayout.BeginArea(new Rect(Screen.width - w - 18f, 18f, w, h), panelStyle);
        GUILayout.Label($"<b>Olivo</b>   <color=#B8E060>{tree.GetAvailableOlives()} / {tree.GetMaxOlives()}</color>", labelStyle);

        if (targetTreeRegrowth != null && !tree.IsFull)
        {
            GUILayout.Label($"<size=12><color=#BBBBBB>Regeneración: {targetTreeRegrowth.Progress01 * 100f:0}%</color></size>", labelStyle);
        }

        GUILayout.Space(6);
        if (harvestSystem.CurrentTool == ToolType.Hands)
        {
            GUILayout.Label("<size=12><color=#FFE27A>[Mantén clic izq.] Recolectar a mano</color></size>", labelStyle);
            DrawProgressBar(w - 28f, 10f, harvestSystem.HandHarvestProgress);
        }
        else
        {
            float cd = tree.GetStickCooldownRemaining();
            string msg = cd > 0f
                ? $"<size=12><color=#CCCCCC>Recargando: {cd:0.0}s</color></size>"
                : "<size=12><color=#FFE27A>[Clic izq.] ¡Golpear ramas!</color></size>";
            GUILayout.Label(msg, labelStyle);
        }

        GUILayout.EndArea();
    }

    /// <summary>Hotbar inferior centrada con 4 huecos grandes e iconos bien visibles (teclas 1-4).</summary>
    private void DrawBottomHotbar()
    {
        const float slotSize = 118f;
        const float gap = 14f;
        float totalW = MaxToolSlots * slotSize + (MaxToolSlots - 1) * gap + 28f;
        float totalH = slotSize + 44f;
        float startX = (Screen.width - totalW) * 0.5f;
        float startY = Screen.height - totalH - 16f;

        GUI.Box(new Rect(startX, startY, totalW, totalH), "", panelStyle);

        for (int i = 0; i < MaxToolSlots; i++)
        {
            float sx = startX + 14f + i * (slotSize + gap);
            float sy = startY + 12f;
            Rect slotRect = new Rect(sx, sy, slotSize, slotSize);

            bool unlocked = IsSlotUnlocked(i);
            bool selected = i == selectedSlotIndex;

            Texture2D bg = selected ? slotSelectedTex : (unlocked ? slotNormalTex : slotLockedTex);
            GUI.DrawTexture(slotRect, bg);

            string keyColor = selected ? "#FFD700" : (unlocked ? "#FFFFFF" : "#666666");
            GUI.Label(new Rect(sx + 7, sy + 5, 24, 22), $"<color={keyColor}>{i + 1}</color>", slotKeyStyle);

            ToolSlot slot = hotbarSlots[i];
            if (slot.icon != null)
            {
                Color prev = GUI.color;
                GUI.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.28f);
                GUI.DrawTexture(new Rect(sx + 15, sy + 8, 88, 88), slot.icon, ScaleMode.ScaleToFit);
                GUI.color = prev;
            }
            else if (i == 0)
            {
                GUI.Label(new Rect(sx, sy + 28, slotSize, 40), "<size=32>✋</size>",
                    new GUIStyle(slotTextStyle) { alignment = TextAnchor.MiddleCenter });
            }

            string nameColor = selected ? "#FFF2B2" : (unlocked ? "#DDDDDD" : "#777777");
            GUI.Label(new Rect(sx + 2, sy + slotSize - 23, slotSize - 4, 21), $"<color={nameColor}>{slot.label}</color>", slotTextStyle);
        }

        GUI.Label(
            new Rect(startX, startY + slotSize + 17f, totalW, 20f),
            "<color=#BBBBBB>1-4 / Rueda: cambiar herramienta  ·  E: interactuar  ·  Esc: pausa</color>",
            controlsHintStyle);
    }

    private void DrawBottomInteractBanner()
    {
        InteractionPoint nearby = GetClosestActivePoint();
        if (nearby == null) return;

        string message = null;
        switch (nearby.PointType)
        {
            case InteractionPointType.MillDeposit: message = "<color=#FFD700>[E]</color> Usar Molino (depositar aceitunas)"; break;
            case InteractionPointType.MillBarrels: message = "<color=#FFD700>[E]</color> Barriles de aceite (recoger aceite)"; break;
            case InteractionPointType.ShopCounter: message = "<color=#FFD700>[E]</color> Mostrador de Tienda (vender / comprar)"; break;
        }
        if (message == null) return;

        float w = 440f, h = 42f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, Screen.height - 236f, w, h);
        GUI.Box(rect, message, promptStyle);
    }

    private void DrawProgressBar(float width, float height, float progress01)
    {
        Rect bg = GUILayoutUtility.GetRect(width, height);
        GUI.DrawTexture(bg, barBgTex);
        if (progress01 > 0.001f)
        {
            Rect fill = new Rect(bg.x + 1, bg.y + 1, (bg.width - 2) * Mathf.Clamp01(progress01), bg.height - 2);
            GUI.DrawTexture(fill, barFillTex);
        }
    }

    // ───────────── VENTANAS (MOLINO / BARRILES / TIENDA / PAUSA) ─────────────

    private void DrawMillDepositWindow()
    {
        if (oilMill == null) { SetActivePanel(ActivePanel.None); return; }

        ProductionManager prod = oilMill.Production;
        int playerOlives = inventory != null ? inventory.GetQuantity("aceituna") : 0;

        float w = 400f, h = 235f;
        GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), panelStyle);
        GUILayout.Label("<color=#E8F0C8>MOLINO DE ACEITE</color>", titleStyle);
        GUILayout.Space(8);

        GUILayout.Label($"<b>Aceitunas en el molino:</b> {oilMill.GetStoredOlives()} / {prod.OliveCapacity}", labelStyle);
        string status = prod.IsProducing
            ? $"Moliendo: {prod.GetProductionProgress() * 100f:0}% ({prod.SecondsLeft:0}s restantes)"
            : "En espera (necesita al menos 5 aceitunas)";
        GUILayout.Label(status, labelStyle);
        GUILayout.Space(4);
        DrawProgressBar(w - 28f, 14f, prod.IsProducing ? prod.GetProductionProgress() : 0f);

        GUILayout.Space(12);
        GUI.enabled = playerOlives > 0 && oilMill.CanDepositOlives(1);
        if (GUILayout.Button($"Depositar aceitunas ({playerOlives} en cesta)", GUILayout.Height(38)))
            oilMill.DepositAllOlives(inventory);
        GUI.enabled = true;

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar (E / Esc)", GUILayout.Height(28))) SetActivePanel(ActivePanel.None);
        GUILayout.EndArea();
    }

    private void DrawMillBarrelsWindow()
    {
        if (oilMill == null) { SetActivePanel(ActivePanel.None); return; }

        int readyOil = oilMill.GetStoredOil();

        float w = 380f, h = 200f;
        GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), panelStyle);
        GUILayout.Label("<color=#F0E09A>BARRILES DE ACEITE</color>", titleStyle);
        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        if (bottleIcon != null) GUILayout.Label(bottleIcon, GUILayout.Width(36), GUILayout.Height(36));
        GUILayout.Space(6);
        GUILayout.Label($"<b>Aceite listo:</b> {readyOil} / {oilMill.Storage.Capacity}", valueStyle, GUILayout.Height(36));
        GUILayout.EndHorizontal();

        GUILayout.Space(12);
        GUI.enabled = readyOil > 0;
        if (GUILayout.Button($"Recoger aceite ({readyOil} disponibles)", GUILayout.Height(38)))
            oilMill.CollectOil(inventory);
        GUI.enabled = true;

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar (E / Esc)", GUILayout.Height(28))) SetActivePanel(ActivePanel.None);
        GUILayout.EndArea();
    }

    private void DrawShopWindow()
    {
        int oilInBag = inventory != null ? inventory.GetQuantity("botella_aceite") : 0;
        int price = sellZone != null ? sellZone.PricePerBottle : 20;

        float w = 460f, h = 400f;
        GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), panelStyle);
        GUILayout.Label($"TIENDA   —   <color=#FFD700>{moneyManager.Money:N0} €</color>", titleStyle);
        GUILayout.Space(8);

        GUILayout.BeginHorizontal();
        if (bottleIcon != null) GUILayout.Label(bottleIcon, GUILayout.Width(38), GUILayout.Height(38));
        GUI.enabled = oilInBag > 0 && sellZone != null;
        if (GUILayout.Button($"Vender aceite ({oilInBag} botellas → +{oilInBag * price} €)", GUILayout.Height(38)))
            sellZone.SellAllOil(inventory);
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        GUILayout.Space(12);
        DrawUpgradeRow(stickToolItem, stickIcon, "Hueco [2] · Vara 3D (6-10 aceitunas/golpe)");
        DrawUpgradeRow(rakeToolItem, rakeIcon, "Hueco [3] · Rastrillo 3D +20 capacidad cesta");
        DrawUpgradeRow(metalStickToolItem, metalStickIcon, "Hueco [4] · Vareador 3D + velocidad x2");
        DrawUpgradeRow(millUpgradeItem, null, "Molino de la almazara x2 más rápido");

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar (E / Esc)", GUILayout.Height(28))) SetActivePanel(ActivePanel.None);
        GUILayout.EndArea();
    }

    private void DrawUpgradeRow(ItemData item, Texture2D icon, string description)
    {
        if (item == null || inventory == null || moneyManager == null) return;

        bool owned = inventory.HasTool(item);
        bool canAfford = moneyManager.CanAfford(item.price);

        GUILayout.BeginHorizontal();
        if (icon != null) GUILayout.Label(icon, GUILayout.Width(44), GUILayout.Height(44));
        GUILayout.Label($"<b>{item.nameId}</b>  <color=#FFD700>({item.price} €)</color>\n<size=11><color=#CCCCCC>{description}</color></size>", labelStyle);

        GUI.enabled = !owned && canAfford;
        if (GUILayout.Button(owned ? "Comprada" : "Comprar", GUILayout.Width(95), GUILayout.Height(40)))
            TryBuyUpgrade(item);
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
    }

    private void DrawPauseWindow()
    {
        float w = 340f, h = 275f;
        GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), panelStyle);

        GUIStyle centeredTitle = new GUIStyle(titleStyle)
        {
            fontSize = 24,
            alignment = TextAnchor.MiddleCenter
        };
        GUILayout.Label("<color=#FFE073>PAUSA</color>", centeredTitle);
        GUILayout.Space(16);

        if (GUILayout.Button("REANUDAR (Esc)", primaryButtonStyle, GUILayout.Height(48)))
        {
            SetActivePanel(ActivePanel.None);
        }

        GUILayout.Space(10);

        if (GUILayout.Button("AJUSTES", secondaryButtonStyle, GUILayout.Height(48)))
        {
            if (MainMenuController.Instance != null)
            {
                MainMenuController.Instance.OpenSettingsFromPause(() => SetActivePanel(ActivePanel.Pause));
            }
        }

        GUILayout.Space(10);

        if (GUILayout.Button("MENÚ PRINCIPAL", dangerButtonStyle, GUILayout.Height(48)))
        {
            SetActivePanel(ActivePanel.None);
            if (MainMenuController.Instance != null) MainMenuController.Instance.OpenMenu();
        }

        GUILayout.EndArea();
    }
}
