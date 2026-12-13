using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// =====================================================================
//  OliveSystemAutoBootstrap.cs — Integración automática al pulsar Play
// ---------------------------------------------------------------------
//  1. En el Editor: crea automáticamente los prefabs en Assets/Resources/
//     a partir de los FBX (Aceituna, Vara, VaraMejorada, Rastrillo) si no
//     existen todavía.
//  2. Al pulsar Play en SampleScene conecta automáticamente los 4 módulos:
//       - Elimina el cubo residual de pruebas "Object" de Fernando.
//       - Olivos (Nicolás)   : Aceituna.prefab en ramas + collider de tronco.
//       - Jugador (Fernando) : Tag "Player" + Inventory + CameraPlayer.
//       - Almazara (Ricardo) : MeshColliders + OilMill + Punto_Molino + Punto_Barriles.
//       - Economía (Andrés)  : MeshCollider + MoneyManager + SellZone + Shop + Punto_Tienda.
//       - Herramientas 3D e iconos PNG en el HUD y la Tienda.
// =====================================================================

/// <summary>Crea prefabs de modelos 3D (si faltan) y conecta el juego completo al pulsar Play.</summary>
public static class OliveSystemAutoBootstrap
{
    // Rutas de modelos 3D (FBX)
    private const string OliveFbxPath = "Assets/Aceituna.fbx";
    private const string StickFbxPath = "Assets/Arts/Tools/Vara.fbx";
    private const string MetalStickFbxPath = "Assets/Arts/Tools/Vara mejor.fbx";
    private const string RakeFbxPath = "Assets/Arts/Tools/Rastrillo.fbx";

    // Rutas de iconos (PNG)
    private const string StickIconPath = "Assets/Arts/Tools/RenderPalo.png";
    private const string MetalStickIconPath = "Assets/Arts/Tools/RenderareadorMetal.png";
    private const string RakeIconPath = "Assets/Arts/Tools/RenderRastrillo.png";
    private const string BottleIconPath = "Assets/Arts/Tools/RenderBotella.png";
    private const string OliveIconPath = "Assets/Arts/RenderAceituna.png";
    private const string HandIconPath = "Assets/Arts/RenderMano.png";

    // Nombres de prefabs en Assets/Resources/
    private const string OliveResourceName = "Aceituna";
    private const string StickResourceName = "Vara";
    private const string MetalStickResourceName = "VaraMejorada";
    private const string RakeResourceName = "Rastrillo";

    // Identificadores unificados con HUDManager y SellZone de Andrés
    private const string OliveItemId = "aceituna";
    private const string OilItemId = "botella_aceite";

    private const string InteractableLayerName = "Interactuable";
    private const string OliveVisualsChildName = "OliveVisuals";
    private const int DecorativeOliveCount = 14;
    private const float DefaultOliveSize = 0.45f;
    private static readonly Color FallbackOliveColor = new Color(0.55f, 0.65f, 0.20f);

    private const float TrunkRadiusFactor = 0.22f;
    private const float TrunkHeightMultiplier = 1.4f;
    private const float BranchInwardPull = 0.35f;

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void SchedulePrefabCreation()
    {
        EditorApplication.delayCall += EnsureAllPrefabsExist;
    }

    private static void EnsureAllPrefabsExist()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        EnsurePrefabFromFbx(OliveFbxPath, $"Assets/Resources/{OliveResourceName}.prefab", "Aceituna", DefaultOliveSize);
        EnsurePrefabFromFbx(StickFbxPath, $"Assets/Resources/{StickResourceName}.prefab", "Vara", 1.4f);
        EnsurePrefabFromFbx(MetalStickFbxPath, $"Assets/Resources/{MetalStickResourceName}.prefab", "VaraMejorada", 1.6f);
        EnsurePrefabFromFbx(RakeFbxPath, $"Assets/Resources/{RakeResourceName}.prefab", "Rastrillo", 1.4f);
    }

    private static void EnsurePrefabFromFbx(string fbxPath, string prefabPath, string rootName, float targetSize)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null) return;

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxAsset == null) return;

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        GameObject root = new GameObject(rootName);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, root.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        DisableComponents<Camera>(model);
        DisableComponents<Light>(model);
        DisableComponents<AudioListener>(model);
        DisableComponents<Collider>(model);

        NormalizeAndCenterModel(model, targetSize);

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[OliveAutoBootstrap] Prefab creado: {prefabPath}");
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        Player fernandoPlayer = Object.FindFirstObjectByType<Player>();
        if (fernandoPlayer == null) return;

        Scene activeScene = SceneManager.GetActiveScene();

        // Eliminamos el cubo de pruebas residual de Fernando ("Object") al iniciar.
        GameObject residualCube = FindSceneObjectByName(activeScene, "Object");
        if (residualCube != null)
        {
            Object.Destroy(residualCube);
        }

        // Quitamos los MeshCollider/Colliders de Quad_group (hierba/decoración) para que no bloqueen el paso.
        GameObject quadGroup = FindSceneObjectByName(activeScene, "Quad_group");
        if (quadGroup != null)
        {
            foreach (Collider col in quadGroup.GetComponentsInChildren<Collider>(includeInactive: true))
            {
                col.enabled = false;
                Object.Destroy(col);
            }
        }

        fernandoPlayer.gameObject.tag = "Player";
        // Ajuste de salto moderado (con masa 70, 480 da ~2.4m de altura; 2000 daba ~41m).
        fernandoPlayer.jumpForce = 1500f;

        // Cargamos prefabs 3D e iconos PNG
        GameObject olivePrefab = Resources.Load<GameObject>(OliveResourceName);
        GameObject stickPrefab = Resources.Load<GameObject>(StickResourceName);
        GameObject metalStickPrefab = Resources.Load<GameObject>(MetalStickResourceName);
        GameObject rakePrefab = Resources.Load<GameObject>(RakeResourceName);

        Texture2D stickIcon = LoadIcon(StickIconPath, "RenderPalo");
        Texture2D metalStickIcon = LoadIcon(MetalStickIconPath, "RenderareadorMetal");
        Texture2D rakeIcon = LoadIcon(RakeIconPath, "RenderRastrillo");
        Texture2D bottleIcon = LoadIcon(BottleIconPath, "RenderBotella");
        Texture2D oliveIcon = LoadIcon(OliveIconPath, "RenderAceituna");
        Texture2D handIcon = LoadIcon(HandIconPath, "RenderMano");

        Material fallbackMaterial = olivePrefab == null ? CreateFallbackOliveMaterial() : null;
        int interactableLayer = LayerMask.NameToLayer(InteractableLayerName);

        ItemData oliveItem = CreateResourceItem(OliveItemId, olivePrefab);
        ItemData oilItem = CreateResourceItem(OilItemId, null);

        // 1. Olivos (Nicolás)
        int treesConfigured = ConfigureExistingTrees(activeScene, olivePrefab, fallbackMaterial, interactableLayer);

        // 2. Jugador + Inventario + Recolección (Fernando + Nicolás)
        Inventory inventory = EnsurePlayerInventory(fernandoPlayer);
        HarvestSystem harvest = EnsureHarvestSystem(fernandoPlayer, inventory, oliveItem);

        // 3. Almazara (Ricardo) + puntos de Molino entero y todos los Barriles
        var (oilMill, millPoints) = ConfigureAlmazara(activeScene, oliveItem, oilItem, interactableLayer);

        // 4. Economía + Punto de venta + Tienda (Andrés) + mostrador amplio y decoración
        MoneyManager moneyManager = fernandoPlayer.GetComponent<MoneyManager>() ?? fernandoPlayer.gameObject.AddComponent<MoneyManager>();
        var (sellZone, shop, shopPoint) = ConfigureTienda(
            activeScene, fernandoPlayer.transform.position, moneyManager, inventory, interactableLayer,
            stickPrefab, rakePrefab, metalStickPrefab);

        var allInteractionPoints = new List<InteractionPoint>(millPoints);
        if (shopPoint != null) allInteractionPoints.Add(shopPoint);

        // 5. Controlador del bucle completo + hotbar de 4 herramientas + HUD espacioso
        ConfigureGameLoopController(
            fernandoPlayer, inventory, harvest, moneyManager,
            oilMill, sellZone, shop, allInteractionPoints,
            stickPrefab, metalStickPrefab, rakePrefab,
            handIcon, stickIcon, metalStickIcon, rakeIcon, bottleIcon, oliveIcon);

        Debug.Log($"[OliveAutoBootstrap] Juego unificado listo: {treesConfigured} árboles, Almazara: {oilMill != null}, Tienda: {shop != null}.");
    }

    private static Texture2D LoadIcon(string editorPath, string resourceName)
    {
#if UNITY_EDITOR
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(editorPath);
        if (tex != null) return tex;
#endif
        return Resources.Load<Texture2D>(resourceName);
    }

    // ───────────── 1. OLIVOS (NICOLÁS) ─────────────

    private static int ConfigureExistingTrees(
        Scene scene,
        GameObject olivePrefab,
        Material fallbackMaterial,
        int interactableLayer)
    {
        var treesToSetup = new List<(GameObject obj, MeshFilter filter, MeshRenderer renderer, MeshCollider tempMeshCol)>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshFilter meshFilter in root.GetComponentsInChildren<MeshFilter>(includeInactive: true))
            {
                GameObject treeObj = meshFilter.gameObject;
                if (!treeObj.name.StartsWith("Tree") || meshFilter.sharedMesh == null) continue;
                if (treeObj.GetComponent<OliveTree>() != null) continue;

                MeshRenderer meshRenderer = treeObj.GetComponent<MeshRenderer>();
                if (meshRenderer == null) continue;

                if (interactableLayer >= 0) treeObj.layer = interactableLayer;

                MeshCollider tempMeshCol = treeObj.AddComponent<MeshCollider>();
                tempMeshCol.sharedMesh = meshFilter.sharedMesh;
                tempMeshCol.convex = false;

                treesToSetup.Add((treeObj, meshFilter, meshRenderer, tempMeshCol));
            }
        }

        Physics.SyncTransforms();

        foreach (var (treeObj, meshFilter, meshRenderer, tempMeshCol) in treesToSetup)
        {
            Transform oliveVisuals = treeObj.transform.Find(OliveVisualsChildName);
            if (oliveVisuals == null)
            {
                oliveVisuals = CreateBranchOlives(
                    treeObj.transform, meshRenderer.bounds, tempMeshCol, olivePrefab, fallbackMaterial);
            }

            tempMeshCol.enabled = false;
            Object.Destroy(tempMeshCol);
            AddTrunkCollider(treeObj, meshFilter.sharedMesh.bounds);

            OliveTree oliveTree = treeObj.AddComponent<OliveTree>();
            oliveTree.SetOliveVisualsRoot(oliveVisuals);

            if (treeObj.GetComponent<TreeRegrowth>() == null)
                treeObj.AddComponent<TreeRegrowth>();
        }

        return treesToSetup.Count;
    }

    private static void AddTrunkCollider(GameObject treeObj, Bounds localBounds)
    {
        CapsuleCollider trunkCollider = treeObj.AddComponent<CapsuleCollider>();
        trunkCollider.direction = 1;

        float minHorizontalExtent = Mathf.Min(localBounds.extents.x, localBounds.extents.z);
        float radius = Mathf.Clamp(minHorizontalExtent * TrunkRadiusFactor, 0.45f, 1.5f);
        float height = Mathf.Max(localBounds.size.y * TrunkHeightMultiplier, radius * 2f);

        trunkCollider.radius = radius;
        trunkCollider.height = height;
        trunkCollider.center = new Vector3(
            localBounds.center.x,
            localBounds.min.y + height * 0.5f,
            localBounds.center.z);
    }

    private static Transform CreateBranchOlives(
        Transform treeParent,
        Bounds worldBounds,
        Collider tempTreeCollider,
        GameObject olivePrefab,
        Material fallbackMaterial)
    {
        const float goldenAngle = 2.39996f;
        const int raySampleCount = 48;

        Transform visualsRoot = new GameObject(OliveVisualsChildName).transform;
        visualsRoot.SetParent(treeParent, false);

        Vector3 branchCenter = new Vector3(
            worldBounds.center.x,
            worldBounds.min.y + worldBounds.size.y * 0.60f,
            worldBounds.center.z);

        float minBranchY = worldBounds.min.y + worldBounds.size.y * 0.44f;
        float maxBranchY = worldBounds.min.y + worldBounds.size.y * 0.78f;
        float rayDistance = worldBounds.size.magnitude;
        float minSpacingSqr = Mathf.Pow(worldBounds.size.magnitude * 0.06f, 2f);

        var placedWorldPoints = new List<Vector3>(DecorativeOliveCount);

        for (int i = 0; i < raySampleCount && placedWorldPoints.Count < DecorativeOliveCount; i++)
        {
            float y = Mathf.Lerp(0.45f, -0.35f, (i + 0.5f) / raySampleCount);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float theta = i * goldenAngle;

            Vector3 outwardDir = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring).normalized;
            Vector3 rayOrigin = branchCenter + outwardDir * rayDistance;

            if (!tempTreeCollider.Raycast(new Ray(rayOrigin, -outwardDir), out RaycastHit hit, rayDistance * 2f))
                continue;

            Vector3 branchPoint = Vector3.Lerp(hit.point, branchCenter, BranchInwardPull);
            if (branchPoint.y < minBranchY || branchPoint.y > maxBranchY || IsTooClose(branchPoint, placedWorldPoints, minSpacingSqr))
                continue;

            placedWorldPoints.Add(branchPoint);

            Vector3 localPos = visualsRoot.InverseTransformPoint(branchPoint);
            GameObject olive = SpawnOliveVisual(olivePrefab, fallbackMaterial, visualsRoot, localPos);
            olive.name = $"OliveVisual_{placedWorldPoints.Count - 1:00}";
        }

        return visualsRoot;
    }

    // ───────────── 2. JUGADOR (FERNANDO + NICOLÁS) ─────────────

    private static Inventory EnsurePlayerInventory(Player fernandoPlayer)
    {
        Inventory inventory = fernandoPlayer.inventory != null
            ? fernandoPlayer.inventory
            : fernandoPlayer.GetComponent<Inventory>();

        if (inventory == null)
            inventory = fernandoPlayer.gameObject.AddComponent<Inventory>();

        if (inventory.maxCapacity < 30)
            inventory.maxCapacity = 30;

        fernandoPlayer.inventory = inventory;
        return inventory;
    }

    private static HarvestSystem EnsureHarvestSystem(Player fernandoPlayer, Inventory inventory, ItemData oliveItem)
    {
        HarvestSystem harvest = fernandoPlayer.GetComponent<HarvestSystem>()
            ?? fernandoPlayer.gameObject.AddComponent<HarvestSystem>();

        harvest.ConfigureIntegration(
            fernandoPlayer.cameraPlayer,
            inventory,
            oliveItem,
            unlockStick: false,
            detectionRadius: 6f);

        return harvest;
    }

    // ───────────── 3. ALMAZARA (RICARDO) ─────────────

    private static (OilMill, List<InteractionPoint>) ConfigureAlmazara(
        Scene scene,
        ItemData oliveItem,
        ItemData oilItem,
        int interactableLayer)
    {
        var points = new List<InteractionPoint>();
        GameObject building = FindSceneObjectByName(scene, "Alamazara");
        if (building == null) return (null, points);

        AddTightMeshColliders(building);
        GameObject extraMillPart = FindSceneObjectByName(scene, "Alamazara.001");
        if (extraMillPart != null) AddTightMeshColliders(extraMillPart);

        OilStorage storage = building.GetComponent<OilStorage>() ?? building.AddComponent<OilStorage>();
        ProductionManager production = building.GetComponent<ProductionManager>() ?? building.AddComponent<ProductionManager>();
        production.Configure(storage);

        OilMill mill = building.GetComponent<OilMill>() ?? building.AddComponent<OilMill>();
        mill.Configure(production, storage, oliveItem, oilItem);

        // 1. Recogemos cualquier InteractionPoint que ya hayas colocado tú en la escena (molino o barriles).
        bool hasManualMill = false;
        bool hasManualBarrels = false;
        foreach (InteractionPoint existing in Object.FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None))
        {
            if (existing.PointType == InteractionPointType.MillDeposit)
            {
                hasManualMill = true;
                SetLayerRecursive(existing.gameObject, interactableLayer);
                points.Add(existing);
            }
            else if (existing.PointType == InteractionPointType.MillBarrels)
            {
                hasManualBarrels = true;
                SetLayerRecursive(existing.gameObject, interactableLayer);
                points.Add(existing);
            }
        }

        // 2. Si no pusiste molino manual: ponemos el molino entero (Alamazara.001 si existe, o zona central de Alamazara)
        //    con capa Interactuable y useWholeObject = true para que funcione mirando a cualquier parte de él.
        if (!hasManualMill)
        {
            Bounds millBounds = GetCombinedBounds(building);
            GameObject millTarget = new GameObject("Molino_Interactuable");
            millTarget.transform.position = new Vector3(millBounds.center.x, millBounds.min.y + 1.5f, millBounds.center.z);
            millTarget.transform.SetParent(building.transform, worldPositionStays: true);

            // Collider del molino entero (trigger amplio alrededor del molino para detectarlo al mirarlo desde cualquier ángulo).
            CapsuleCollider millCol = millTarget.AddComponent<CapsuleCollider>();
            millCol.isTrigger = true;
            millCol.radius = Mathf.Clamp(Mathf.Min(millBounds.extents.x, millBounds.extents.z) * 0.35f, 1.8f, 4f);
            millCol.height = 4f;
            SetLayerRecursive(millTarget, interactableLayer);

            InteractionPoint millPoint = millTarget.AddComponent<InteractionPoint>();
            millPoint.Configure(InteractionPointType.MillDeposit, radius: 4f, useWholeObject: true);
            points.Add(millPoint);
        }

        // 3. Si no pusiste barriles manuales: buscamos cualquier objeto llamado "Barril"/"Barrel",
        //    y si están fusionados en la malla creamos los 2 barriles laterales (izquierdo y derecho) con collider propio.
        if (!hasManualBarrels)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(includeInactive: true))
                {
                    if (t.name.IndexOf("barril", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || t.name.IndexOf("barrel", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        SetLayerRecursive(t.gameObject, interactableLayer);
                        InteractionPoint bp = t.GetComponent<InteractionPoint>() ?? t.gameObject.AddComponent<InteractionPoint>();
                        bp.Configure(InteractionPointType.MillBarrels, radius: 3.5f, useWholeObject: true);
                        points.Add(bp);
                        hasManualBarrels = true;
                    }
                }
            }
        }

        if (!hasManualBarrels)
        {
            Bounds millBounds = GetCombinedBounds(building);
            Vector3 rightOffset = building.transform.right * (millBounds.extents.x * 0.45f);
            Vector3 baseCenter = new Vector3(millBounds.center.x, millBounds.min.y + 1.2f, millBounds.center.z);

            points.Add(CreateBarrelZone("Barriles_Derecha", building.transform, baseCenter + rightOffset, interactableLayer));
            points.Add(CreateBarrelZone("Barriles_Izquierda", building.transform, baseCenter - rightOffset, interactableLayer));
        }

        return (mill, points);
    }

    private static InteractionPoint CreateBarrelZone(string name, Transform parent, Vector3 worldPos, int interactableLayer)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = worldPos;
        obj.transform.SetParent(parent, worldPositionStays: true);

        CapsuleCollider col = obj.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.radius = 2f;
        col.height = 3f;
        SetLayerRecursive(obj, interactableLayer);

        InteractionPoint point = obj.AddComponent<InteractionPoint>();
        point.Configure(InteractionPointType.MillBarrels, radius: 3.5f, useWholeObject: true);
        return point;
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        if (layer < 0 || obj == null) return;
        foreach (Transform t in obj.GetComponentsInChildren<Transform>(includeInactive: true))
            t.gameObject.layer = layer;
    }

    // ───────────── 4. TIENDA, MOSTRADOR AMPLIO Y DECORACIÓN (ANDRÉS) ─────────────

    private static (SellZone, Shop, InteractionPoint) ConfigureTienda(
        Scene scene,
        Vector3 playerStartPos,
        MoneyManager moneyManager,
        Inventory inventory,
        int interactableLayer,
        GameObject stickPrefab,
        GameObject rakePrefab,
        GameObject metalStickPrefab)
    {
        GameObject building = FindSceneObjectByName(scene, "Tienda");
        if (building == null) return (null, null, null);

        AddTightMeshColliders(building);

        SellZone sellZone = building.GetComponent<SellZone>() ?? building.AddComponent<SellZone>();
        sellZone.Configure(moneyManager, price: 20);

        Shop shop = building.GetComponent<Shop>() ?? building.AddComponent<Shop>();
        shop.Configure(moneyManager, inventory);

        Bounds shopBounds = GetCombinedBounds(building);

        // Decoración: botellas pequeñas sobre superficies horizontales del mostrador
        // y soporte exterior junto a la tienda para las 3 herramientas grandes.
        DecorateShopCounter(building.transform, shopBounds, playerStartPos, stickPrefab, rakePrefab, metalStickPrefab);

        // Interacción amplia a lo largo de todo el mostrador (funciona al acercarse o al mirarlo).
        InteractionPoint shopPoint = null;
        foreach (InteractionPoint existing in Object.FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None))
        {
            if (existing.PointType == InteractionPointType.ShopCounter)
            {
                shopPoint = existing;
                SetLayerRecursive(shopPoint.gameObject, interactableLayer);
                break;
            }
        }

        if (shopPoint == null)
        {
            GameObject counterZone = new GameObject("Punto_Tienda_Mostrador");
            counterZone.transform.position = new Vector3(shopBounds.center.x, shopBounds.min.y + 1.5f, shopBounds.center.z);
            counterZone.transform.rotation = building.transform.rotation;
            counterZone.transform.SetParent(building.transform, worldPositionStays: true);

            // BoxCollider trigger ajustado SOLO a la tienda/mostrador (excluye la decoración exterior).
            BoxCollider col = counterZone.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(
                Mathf.Max(shopBounds.size.x * 0.72f, 3.5f),
                3.2f,
                Mathf.Max(shopBounds.size.z * 0.72f, 3.5f));
            SetLayerRecursive(counterZone, interactableLayer);

            shopPoint = counterZone.AddComponent<InteractionPoint>();
            shopPoint.Configure(InteractionPointType.ShopCounter, radius: 2.5f, useWholeObject: true);
        }

        return (sellZone, shop, shopPoint);
    }

    /// <summary>
    /// Coloca las botellas pequeñas sobre superficies horizontales reales del mostrador
    /// y las 3 herramientas grandes en un expositor de madera justo fuera de la tienda.
    /// La decoración se deja como hermana de Tienda (no hija) para no ampliar su zona de interacción.
    /// </summary>
    private static void DecorateShopCounter(
        Transform shopParent,
        Bounds shopBounds,
        Vector3 playerStartPos,
        GameObject stickPrefab,
        GameObject rakePrefab,
        GameObject metalStickPrefab)
    {
        Transform decorParent = shopParent.parent;
        if ((decorParent != null && decorParent.Find("Tienda_Decoracion") != null)
            || shopParent.Find("Tienda_Decoracion") != null)
            return;

        Physics.SyncTransforms();

        Transform decorRoot = new GameObject("Tienda_Decoracion").transform;
        decorRoot.position = Vector3.zero;
        decorRoot.rotation = Quaternion.identity;
        if (decorParent != null) decorRoot.SetParent(decorParent, worldPositionStays: true);

        Collider shopCollider = shopParent.GetComponent<Collider>();
        Vector3 right = shopParent.right;

        Material templateMat = shopParent.GetComponentInChildren<Renderer>()?.sharedMaterial;
        Material glassMat = CreateSimpleMaterial("M_BottleGlass", new Color(0.28f, 0.45f, 0.14f), templateMat);
        Material corkMat = CreateSimpleMaterial("M_BottleCork", new Color(0.62f, 0.44f, 0.25f), templateMat);
        Material woodMat = CreateSimpleMaterial("M_RackWood", new Color(0.45f, 0.30f, 0.16f), templateMat);

        // 1. Botellas en el mostrador: encontramos la tabla del mostrador y la CENTRAMOS
        //    entre sus bordes interior y exterior, situando 3 botellas separadas cerca de la esquina.
        float counterMinY = shopBounds.min.y + 0.45f;
        float counterMaxY = shopBounds.min.y + shopBounds.size.y * 0.52f;
        float rayStartY = shopBounds.min.y + shopBounds.size.y * 0.58f;

        Vector3 towardPlayer = playerStartPos - shopBounds.center;
        towardPlayer.y = 0f;
        if (towardPlayer.sqrMagnitude < 0.01f) towardPlayer = shopParent.forward;
        towardPlayer.Normalize();

        Vector3 sideAxis = Vector3.Cross(Vector3.up, towardPlayer).normalized;

        // Buscamos un punto válido sobre la tabla del mostrador.
        Vector3 anchorOnCounter = Vector3.zero;
        bool foundCounter = false;
        float[] depthOffsets = { 0.35f, 0.25f, 0.45f, 0.15f, 0.55f };

        foreach (float depthFrac in depthOffsets)
        {
            if (foundCounter) break;
            float forwardShift = Mathf.Min(shopBounds.extents.x, shopBounds.extents.z) * depthFrac;
            for (int s = -2; s <= 2; s++)
            {
                Vector3 probe = new Vector3(shopBounds.center.x, rayStartY, shopBounds.center.z)
                    + towardPlayer * forwardShift
                    + sideAxis * (s * 0.8f);

                if (TryFindCounterSurface(probe, shopCollider, counterMinY, counterMaxY, out Vector3 hitPos))
                {
                    anchorOnCounter = hitPos;
                    foundCounter = true;
                    break;
                }
            }
        }

        if (foundCounter)
        {
            // Medimos el ancho real del mostrador en ambos ejes horizontales de la tienda para centrar las botellas.
            Vector3 shopRight = shopParent.right;
            Vector3 shopFwd = shopParent.forward;

            float spanRight = MeasureCounterSpan(anchorOnCounter, shopRight, rayStartY, shopCollider, counterMinY, counterMaxY, out float midRight);
            float spanFwd = MeasureCounterSpan(anchorOnCounter, shopFwd, rayStartY, shopCollider, counterMinY, counterMaxY, out float midFwd);

            // El eje más largo es a lo largo del mostrador; el más corto es su grosor (centramos ahí).
            Vector3 alongAxis = spanRight >= spanFwd ? shopRight : shopFwd;
            Vector3 acrossAxis = spanRight >= spanFwd ? shopFwd : shopRight;
            float alongSpan = Mathf.Max(spanRight, spanFwd);
            float acrossMid = spanRight >= spanFwd ? midFwd : midRight;
            float alongMid = spanRight >= spanFwd ? midRight : midFwd;

            // Centramos las 3 botellas y las desplazamos un poco hacia el lado del cliente (towardPlayer).
            const float bottleSpacing = 0.5f;
            float customerSign = Vector3.Dot(acrossAxis, towardPlayer) >= 0f ? 1f : -1f;
            Vector3 groupCenter = anchorOnCounter + acrossAxis * (acrossMid + customerSign * 0.18f) + alongAxis * alongMid;

            for (int i = -1; i <= 1; i++)
            {
                Vector3 probe = new Vector3(groupCenter.x, rayStartY, groupCenter.z) + alongAxis * (i * bottleSpacing);
                if (TryFindCounterSurface(probe, shopCollider, counterMinY, counterMaxY, out Vector3 bottlePos))
                {
                    CreateDecorativeOilBottle(decorRoot, bottlePos, glassMat, corkMat, scaleMultiplier: 1.45f);
                }
            }
        }

        // 2. Herramientas grandes + soporte mucho más grande y visible junto a la tienda.
        Vector3 edgePoint = shopBounds.ClosestPoint(shopBounds.center + towardPlayer * (shopBounds.size.magnitude + 5f));
        Vector3 rackOriginProbe = new Vector3(edgePoint.x, shopBounds.max.y + 2f, edgePoint.z)
            + towardPlayer * 0.5f
            + sideAxis * 1.20f;

        Vector3 rackGround = FindSupportSurface(rackOriginProbe, null, shopBounds.min.y);
        Quaternion rackRot = Quaternion.LookRotation(-towardPlayer, Vector3.up);

        CreateToolRack(decorRoot, rackGround, rackRot, woodMat);

        // Separamos la base de las herramientas un poco por delante del soporte (+towardPlayer * 0.55f)
        // para que al inclinarse 18° hacia la tienda descansen apoyadas en la barra sin atravesarla.
        Quaternion toolTiltRot = rackRot * Quaternion.Euler(18f, 0f, 0f);
        Vector3 toolsFrontBase = rackGround + towardPlayer * 0.55f + Vector3.up * 4f;
        const float displayToolScale = 3.5f;
        PlaceDisplayToolOnGround(stickPrefab, decorRoot, toolsFrontBase - sideAxis * 1.25f, rackGround.y, toolTiltRot, displayToolScale);
        PlaceDisplayToolOnGround(rakePrefab, decorRoot, toolsFrontBase, rackGround.y, toolTiltRot, displayToolScale);
        PlaceDisplayToolOnGround(metalStickPrefab, decorRoot, toolsFrontBase + sideAxis * 1.25f, rackGround.y, toolTiltRot, displayToolScale);
    }

    /// <summary>Mide cuánto mide la superficie horizontal del mostrador en una dirección y devuelve su centro relativo.</summary>
    private static float MeasureCounterSpan(
        Vector3 origin,
        Vector3 axis,
        float rayStartY,
        Collider shopCollider,
        float minY,
        float maxY,
        out float midOffset)
    {
        const float step = 0.12f;
        const int maxSteps = 35;

        float posMax = 0f;
        for (int i = 1; i <= maxSteps; i++)
        {
            Vector3 p = new Vector3(origin.x, rayStartY, origin.z) + axis * (i * step);
            if (TryFindCounterSurface(p, shopCollider, minY, maxY, out _)) posMax = i * step;
            else break;
        }

        float negMax = 0f;
        for (int i = 1; i <= maxSteps; i++)
        {
            Vector3 p = new Vector3(origin.x, rayStartY, origin.z) - axis * (i * step);
            if (TryFindCounterSurface(p, shopCollider, minY, maxY, out _)) negMax = i * step;
            else break;
        }

        midOffset = (posMax - negMax) * 0.5f;
        return posMax + negMax;
    }

    /// <summary>Busca una superficie horizontal a la altura del mostrador (ni suelo ni techo).</summary>
    private static bool TryFindCounterSurface(
        Vector3 rayOrigin,
        Collider shopCollider,
        float minY,
        float maxY,
        out Vector3 point)
    {
        if (shopCollider != null)
        {
            Ray downRay = new Ray(rayOrigin, Vector3.down);
            if (shopCollider.Raycast(downRay, out RaycastHit hit, 12f)
                && hit.normal.y > 0.85f
                && hit.point.y >= minY
                && hit.point.y <= maxY)
            {
                point = hit.point;
                return true;
            }
        }

        point = Vector3.zero;
        return false;
    }

    /// <summary>Expositor de madera grande para apoyar las herramientas junto a la tienda.</summary>
    private static void CreateToolRack(Transform parent, Vector3 groundPos, Quaternion rot, Material woodMat)
    {
        GameObject rack = new GameObject("ExpositorHerramientas");
        rack.transform.SetPositionAndRotation(groundPos, rot);
        rack.transform.SetParent(parent, worldPositionStays: true);

        CreateWoodPart(rack.transform, new Vector3(-2.0f, 1.40f, 0f), new Vector3(0.22f, 2.80f, 0.22f), woodMat);
        CreateWoodPart(rack.transform, new Vector3(2.0f, 1.40f, 0f), new Vector3(0.22f, 2.80f, 0.22f), woodMat);
        CreateWoodPart(rack.transform, new Vector3(0f, 2.40f, 0f), new Vector3(4.30f, 0.22f, 0.22f), woodMat);
    }

    private static void CreateWoodPart(Transform parent, Vector3 localPos, Vector3 localScale, Material woodMat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = woodMat;
        // Conserva su BoxCollider ajustado exactamente a la tabla de madera.
    }

    private static Vector3 FindSupportSurface(Vector3 rayOrigin, Collider preferredCollider, float fallbackY)
    {
        Ray downRay = new Ray(rayOrigin, Vector3.down);
        if (preferredCollider != null && preferredCollider.Raycast(downRay, out RaycastHit shopHit, 20f))
            return shopHit.point;

        if (Physics.Raycast(downRay, out RaycastHit worldHit, 30f))
            return worldHit.point;

        return new Vector3(rayOrigin.x, fallbackY, rayOrigin.z);
    }

    private static void CreateDecorativeOilBottle(
        Transform parent,
        Vector3 worldPos,
        Material glassMat,
        Material corkMat,
        float scaleMultiplier = 1f)
    {
        GameObject bottle = new GameObject("BotellaDecorativa");
        bottle.transform.position = worldPos;
        bottle.transform.localScale = Vector3.one * scaleMultiplier;
        bottle.transform.SetParent(parent, worldPositionStays: true);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.transform.SetParent(bottle.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        body.transform.localScale = new Vector3(0.16f, 0.18f, 0.16f);
        body.GetComponent<Renderer>().sharedMaterial = glassMat;
        ReplaceWithMeshCollider(body);

        GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        neck.transform.SetParent(bottle.transform, false);
        neck.transform.localPosition = new Vector3(0f, 0.40f, 0f);
        neck.transform.localScale = new Vector3(0.06f, 0.08f, 0.06f);
        neck.GetComponent<Renderer>().sharedMaterial = glassMat;
        ReplaceWithMeshCollider(neck);

        GameObject cork = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cork.transform.SetParent(bottle.transform, false);
        cork.transform.localPosition = new Vector3(0f, 0.50f, 0f);
        cork.transform.localScale = new Vector3(0.055f, 0.03f, 0.055f);
        cork.GetComponent<Renderer>().sharedMaterial = corkMat;
        ReplaceWithMeshCollider(cork);
    }

    private static void ReplaceWithMeshCollider(GameObject obj)
    {
        Collider existing = obj.GetComponent<Collider>();
        if (existing != null)
        {
            existing.enabled = false;
            Object.Destroy(existing);
        }

        MeshFilter mf = obj.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            MeshCollider mc = obj.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
        }
    }

    private static void PlaceDisplayToolOnGround(
        GameObject prefab,
        Transform parent,
        Vector3 rayOrigin,
        float fallbackY,
        Quaternion baseRot,
        float scaleMultiplier = 1f)
    {
        if (prefab == null) return;

        Vector3 groundPos = FindSupportSurface(rayOrigin, null, fallbackY);
        GameObject tool = Object.Instantiate(prefab, groundPos, baseRot, parent);
        tool.name = $"Decor_{prefab.name}";
        tool.transform.localScale *= scaleMultiplier;

        // Añadimos MeshCollider exacto a la malla de la herramienta decorativa del expositor.
        AddTightMeshColliders(tool);

        // Subimos la herramienta lo exacto para que su base descanse sobre el suelo sin hundirse ni flotar.
        Bounds b = GetCombinedBounds(tool);
        float deltaY = groundPos.y - b.min.y;
        tool.transform.position += Vector3.up * deltaY;
    }

    /// <summary>
    /// Crea un material URP seguro para Builds clonando un material ya usado en la escena
    /// (así el shader URP/Lit nunca se elimina al compilar el .exe ni sale rosa).
    /// </summary>
    private static Material CreateSimpleMaterial(string name, Color color, Material urpTemplate = null)
    {
        Material mat;
        if (urpTemplate != null)
        {
            mat = new Material(urpTemplate) { name = name };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            return mat;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader != null)
        {
            mat = new Material(shader) { name = name, color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return mat;
        }

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mat = new Material(temp.GetComponent<Renderer>().sharedMaterial) { name = name, color = color };
        Object.Destroy(temp);
        return mat;
    }

    // ───────────── 5. BUCLE COMPLETO, HERRAMIENTA 3D E ICONOS ─────────────

    private static void ConfigureGameLoopController(
        Player fernandoPlayer,
        Inventory inventory,
        HarvestSystem harvest,
        MoneyManager moneyManager,
        OilMill oilMill,
        SellZone sellZone,
        Shop shop,
        List<InteractionPoint> interactionPoints,
        GameObject stickPrefab,
        GameObject metalStickPrefab,
        GameObject rakePrefab,
        Texture2D handIcon,
        Texture2D stickIcon,
        Texture2D metalStickIcon,
        Texture2D rakeIcon,
        Texture2D bottleIcon,
        Texture2D oliveIcon)
    {
        GameLoopController controller = fernandoPlayer.GetComponent<GameLoopController>()
            ?? fernandoPlayer.gameObject.AddComponent<GameLoopController>();

        PivotCamera pivotCam = fernandoPlayer.pivotCamera != null
            ? fernandoPlayer.pivotCamera.GetComponent<PivotCamera>()
            : fernandoPlayer.GetComponentInChildren<PivotCamera>();

        Transform cameraTransform = fernandoPlayer.cameraPlayer != null
            ? fernandoPlayer.cameraPlayer.transform
            : (Camera.main != null ? Camera.main.transform : fernandoPlayer.transform);

        ItemData stickItem = CreateToolItem("Vara de Madera", price: 40, olivesPerHarvest: 8, prefab: stickPrefab);
        ItemData rakeItem = CreateToolItem("Rastrillo", price: 60, olivesPerHarvest: 6, prefab: rakePrefab);
        ItemData metalStickItem = CreateToolItem("Vareador de Metal", price: 90, olivesPerHarvest: 12, prefab: metalStickPrefab);
        ItemData millItem = CreateToolItem("Molino Mejorado", price: 80, olivesPerHarvest: 1, prefab: null);

        controller.Configure(
            inventory, harvest, fernandoPlayer.cameraPlayer, pivotCam, cameraTransform, moneyManager,
            oilMill, sellZone, shop, interactionPoints,
            stickItem, rakeItem, metalStickItem, millItem,
            handIcon, stickIcon, rakeIcon, metalStickIcon, bottleIcon, oliveIcon);
    }

    // ───────────── UTILIDADES ─────────────

    private static InteractionPoint FindOrCreateInteractionPoint(
        InteractionPointType type,
        string defaultName,
        Transform parent,
        Vector3 worldPosition,
        float radius)
    {
        foreach (InteractionPoint existing in Object.FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None))
        {
            if (existing.PointType == type) return existing;
        }

        GameObject pointObj = new GameObject(defaultName);
        pointObj.transform.position = worldPosition;
        pointObj.transform.SetParent(parent, worldPositionStays: true);

        InteractionPoint point = pointObj.AddComponent<InteractionPoint>();
        point.Configure(type, radius);
        return point;
    }

    private static Bounds GetCombinedBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one * 2f);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void AddTightMeshColliders(GameObject root)
    {
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(includeInactive: true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.gameObject.GetComponent<Collider>() != null) continue;

            MeshCollider col = mf.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = mf.sharedMesh;
            col.convex = false;
        }
    }

    private static GameObject FindSceneObjectByName(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(includeInactive: true))
            {
                if (t.name == objectName) return t.gameObject;
            }
        }
        return null;
    }

    private static ItemData CreateResourceItem(string nameId, GameObject prefab)
    {
        ItemData data = ScriptableObject.CreateInstance<ItemData>();
        data.name = nameId;
        data.nameId = nameId;
        data.size = 1;
        data.type = ItemData.ItemType.Object;
        data.prefab = prefab;
        return data;
    }

    private static ItemData CreateToolItem(string nameId, int price, int olivesPerHarvest, GameObject prefab)
    {
        ItemData data = ScriptableObject.CreateInstance<ItemData>();
        data.name = nameId;
        data.nameId = nameId;
        data.size = 0;
        data.type = ItemData.ItemType.Tool;
        data.price = price;
        data.olivesPerHarvest = olivesPerHarvest;
        data.prefab = prefab;
        return data;
    }

    private static bool IsTooClose(Vector3 candidate, List<Vector3> existing, float minSpacingSqr)
    {
        for (int i = 0; i < existing.Count; i++)
        {
            if ((existing[i] - candidate).sqrMagnitude < minSpacingSqr) return true;
        }
        return false;
    }

    private static GameObject SpawnOliveVisual(GameObject olivePrefab, Material fallbackMaterial, Transform parent, Vector3 localPosition)
    {
        if (olivePrefab == null)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(parent, false);
            sphere.transform.localPosition = localPosition;
            sphere.transform.localScale = Vector3.one * DefaultOliveSize;
            sphere.GetComponent<Renderer>().sharedMaterial = fallbackMaterial;
            DisableComponents<Collider>(sphere);
            return sphere;
        }

        GameObject instance = Object.Instantiate(olivePrefab, parent, false);
        instance.transform.localPosition = localPosition;
        instance.transform.localRotation = Quaternion.Euler(
            Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));
        return instance;
    }

    private static void NormalizeAndCenterModel(GameObject model, float targetSize)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);

        float maxSide = Mathf.Max(combined.size.x, combined.size.y, combined.size.z);
        if (maxSide > 0.0001f) model.transform.localScale *= targetSize / maxSide;

        combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
        model.transform.position -= combined.center;
    }

    private static void DisableComponents<T>(GameObject root) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(includeInactive: true))
        {
            if (component is Behaviour behaviour) behaviour.enabled = false;
            else if (component is Collider collider) collider.enabled = false;
        }
    }

    private static Material CreateFallbackOliveMaterial()
    {
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Material material = new Material(temp.GetComponent<Renderer>().sharedMaterial)
        {
            name = "M_Olive_Fallback",
            color = FallbackOliveColor
        };
        Object.Destroy(temp);
        return material;
    }
}
