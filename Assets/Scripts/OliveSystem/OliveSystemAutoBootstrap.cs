using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// =====================================================================
//  OliveSystemAutoBootstrap.cs — Arranque automático al pulsar Play
// ---------------------------------------------------------------------
//  1. En el Editor: si todavía no existe "Assets/Resources/Aceituna.prefab",
//     lo crea a partir de "Assets/Assets/Aceituna.fbx" con el pivote centrado.
//  2. Al pulsar Play en SampleScene (sin tocar menús ni la escena):
//       - Coloca las aceitunas en la zona de RAMAS de cada árbol (usando un
//         MeshCollider temporal para localizar la copa y metiéndolas hacia
//         dentro para evitar los bordes transparentes de las hojas).
//       - Pone un CapsuleCollider estrecho en el TRONCO (parte de abajo)
//         y lo bastante alto como para tener que rodearlo sin poder saltarlo.
//       - Conecta el Player de Fernando con Inventory, HarvestSystem y HUD.
// =====================================================================

/// <summary>Crea el prefab de aceituna (si falta) y configura la escena automáticamente al pulsar Play.</summary>
public static class OliveSystemAutoBootstrap
{
    private const string OliveFbxPath = "Assets/Assets/Aceituna.fbx";
    private const string OlivePrefabPath = "Assets/Resources/Aceituna.prefab";
    private const string OliveResourceName = "Aceituna";

    private const string InteractableLayerName = "Interactuable";
    private const string OliveVisualsChildName = "OliveVisuals";
    private const int DecorativeOliveCount = 14;
    private const float DefaultOliveSize = 0.45f; // Tamaño inicial del prefab en metros
    private static readonly Color FallbackOliveColor = new Color(0.55f, 0.65f, 0.20f);

    // Ajuste del collider del tronco (proporción respecto al tamaño del árbol).
    private const float TrunkRadiusFactor = 0.22f;
    private const float TrunkHeightMultiplier = 1.4f; // Alto para que no se pueda saltar por encima

    // Ajuste de colocación en las ramas: mete las aceitunas hacia dentro para no quedar en bordes transparentes.
    private const float BranchInwardPull = 0.35f;

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void ScheduleOlivePrefabCreation()
    {
        EditorApplication.delayCall += EnsureOlivePrefabExists;
    }

    /// <summary>Crea Assets/Resources/Aceituna.prefab a partir de Aceituna.fbx si aún no existe.</summary>
    private static void EnsureOlivePrefabExists()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(OlivePrefabPath) != null)
        {
            return;
        }

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(OliveFbxPath);
        if (fbxAsset == null)
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        GameObject root = new GameObject("Aceituna");
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, root.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        DisableComponents<Camera>(model);
        DisableComponents<Light>(model);
        DisableComponents<AudioListener>(model);
        DisableComponents<Collider>(model);

        NormalizeAndCenterModel(model, DefaultOliveSize);

        PrefabUtility.SaveAsPrefabAsset(root, OlivePrefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[OliveAutoBootstrap] Prefab creado automáticamente: {OlivePrefabPath}");
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        Player fernandoPlayer = Object.FindFirstObjectByType<Player>();
        if (fernandoPlayer == null)
        {
            return;
        }

        GameObject olivePrefab = Resources.Load<GameObject>(OliveResourceName);
        Material fallbackMaterial = olivePrefab == null ? CreateFallbackOliveMaterial() : null;
        int interactableLayer = LayerMask.NameToLayer(InteractableLayerName);

        int treesConfigured = ConfigureExistingTrees(
            SceneManager.GetActiveScene(), olivePrefab, fallbackMaterial, interactableLayer);

        ConfigurePlayer(fernandoPlayer, olivePrefab);

        if (treesConfigured > 0)
        {
            string prefabInfo = olivePrefab != null ? olivePrefab.name : "esfera de respaldo";
            Debug.Log($"[OliveAutoBootstrap] Listo: {treesConfigured} árboles con collider de tronco y '{prefabInfo}' en las ramas.");
        }
    }

    /// <summary>Configura los árboles existentes: aceitunas en las ramas y collider alto en el tronco.</summary>
    private static int ConfigureExistingTrees(
        Scene scene,
        GameObject olivePrefab,
        Material fallbackMaterial,
        int interactableLayer)
    {
        var treesToSetup = new List<(GameObject obj, MeshFilter filter, MeshRenderer renderer, MeshCollider tempMeshCol)>();

        // Paso 1: añadimos un MeshCollider TEMPORAL solo para localizar la forma de las ramas.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MeshFilter meshFilter in root.GetComponentsInChildren<MeshFilter>(includeInactive: true))
            {
                GameObject treeObj = meshFilter.gameObject;
                if (!treeObj.name.StartsWith("Tree") || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                if (treeObj.GetComponent<OliveTree>() != null)
                {
                    continue;
                }

                MeshRenderer meshRenderer = treeObj.GetComponent<MeshRenderer>();
                if (meshRenderer == null)
                {
                    continue;
                }

                if (interactableLayer >= 0)
                {
                    treeObj.layer = interactableLayer;
                }

                MeshCollider tempMeshCol = treeObj.AddComponent<MeshCollider>();
                tempMeshCol.sharedMesh = meshFilter.sharedMesh;
                tempMeshCol.convex = false;

                treesToSetup.Add((treeObj, meshFilter, meshRenderer, tempMeshCol));
            }
        }

        // Sincronizamos PhysX una sola vez para que los MeshCollider temporales respondan al Raycast.
        Physics.SyncTransforms();

        // Paso 2: colocamos las aceitunas en las ramas, quitamos el MeshCollider temporal y ponemos el del tronco.
        foreach (var (treeObj, meshFilter, meshRenderer, tempMeshCol) in treesToSetup)
        {
            Transform oliveVisuals = treeObj.transform.Find(OliveVisualsChildName);
            if (oliveVisuals == null)
            {
                oliveVisuals = CreateBranchOlives(
                    treeObj.transform, meshRenderer.bounds, tempMeshCol, olivePrefab, fallbackMaterial);
            }

            // Quitamos el MeshCollider temporal y ponemos el CapsuleCollider definitivo en el tronco.
            tempMeshCol.enabled = false;
            Object.Destroy(tempMeshCol);
            AddTrunkCollider(treeObj, meshFilter.sharedMesh.bounds);

            OliveTree oliveTree = treeObj.AddComponent<OliveTree>();
            oliveTree.SetOliveVisualsRoot(oliveVisuals);

            if (treeObj.GetComponent<TreeRegrowth>() == null)
            {
                treeObj.AddComponent<TreeRegrowth>();
            }
        }

        return treesToSetup.Count;
    }

    /// <summary>
    /// Añade un CapsuleCollider estrecho en el tronco (parte de abajo) y más alto que el árbol
    /// para que el jugador tenga que rodear el tronco y no pueda saltarlo por encima.
    /// </summary>
    private static void AddTrunkCollider(GameObject treeObj, Bounds localBounds)
    {
        CapsuleCollider trunkCollider = treeObj.AddComponent<CapsuleCollider>();
        trunkCollider.direction = 1; // Eje Y (vertical)

        float minHorizontalExtent = Mathf.Min(localBounds.extents.x, localBounds.extents.z);
        float radius = Mathf.Clamp(minHorizontalExtent * TrunkRadiusFactor, 0.45f, 1.5f);
        float height = Mathf.Max(localBounds.size.y * TrunkHeightMultiplier, radius * 2f);

        trunkCollider.radius = radius;
        trunkCollider.height = height;
        // La base del collider apoya justo en la base del tronco (localBounds.min.y).
        trunkCollider.center = new Vector3(
            localBounds.center.x,
            localBounds.min.y + height * 0.5f,
            localBounds.center.z);
    }

    /// <summary>
    /// Coloca las aceitunas en la zona de ramas del árbol:
    ///   - Lanza rayos contra el MeshCollider temporal de ESTE árbol.
    ///   - Filtra a la franja media-alta (donde nacen las ramas).
    ///   - Mete cada punto hacia el centro de las ramas (BranchInwardPull) para evitar
    ///     que queden flotando sobre los bordes transparentes de las texturas de hojas.
    /// </summary>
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

        // Centro de la zona de ramas (un poco más bajo que la punta superior de las hojas).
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
            {
                continue;
            }

            // Metemos el punto hacia dentro de la rama para no quedar sobre píxeles transparentes del quad.
            Vector3 branchPoint = Vector3.Lerp(hit.point, branchCenter, BranchInwardPull);

            if (branchPoint.y < minBranchY || branchPoint.y > maxBranchY || IsTooClose(branchPoint, placedWorldPoints, minSpacingSqr))
            {
                continue;
            }

            placedWorldPoints.Add(branchPoint);

            Vector3 localPos = visualsRoot.InverseTransformPoint(branchPoint);
            GameObject olive = SpawnOliveVisual(olivePrefab, fallbackMaterial, visualsRoot, localPos);
            olive.name = $"OliveVisual_{placedWorldPoints.Count - 1:00}";
        }

        return visualsRoot;
    }

    private static bool IsTooClose(Vector3 candidate, List<Vector3> existing, float minSpacingSqr)
    {
        for (int i = 0; i < existing.Count; i++)
        {
            if ((existing[i] - candidate).sqrMagnitude < minSpacingSqr)
            {
                return true;
            }
        }
        return false;
    }

    private static GameObject SpawnOliveVisual(
        GameObject olivePrefab,
        Material fallbackMaterial,
        Transform parent,
        Vector3 localPosition)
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

    private static void ConfigurePlayer(Player fernandoPlayer, GameObject olivePrefab)
    {
        GameObject playerObj = fernandoPlayer.gameObject;

        if (playerObj.GetComponent<HarvestSystem>() != null)
        {
            return;
        }

        Inventory inventory = fernandoPlayer.inventory != null
            ? fernandoPlayer.inventory
            : playerObj.GetComponent<Inventory>();

        if (inventory == null)
        {
            inventory = playerObj.AddComponent<Inventory>();
            inventory.maxCapacity = 30;
        }
        fernandoPlayer.inventory = inventory;

        ItemData oliveItem = ScriptableObject.CreateInstance<ItemData>();
        oliveItem.name = "OliveItemData";
        oliveItem.nameId = "Olive";
        oliveItem.size = 1;
        oliveItem.type = ItemData.ItemType.Object;
        oliveItem.prefab = olivePrefab;

        HarvestSystem harvest = playerObj.AddComponent<HarvestSystem>();
        harvest.ConfigureIntegration(
            fernandoPlayer.cameraPlayer,
            inventory,
            oliveItem,
            unlockStick: true,
            detectionRadius: 6f);

        if (playerObj.GetComponent<HarvestDebugHUD>() == null)
        {
            playerObj.AddComponent<HarvestDebugHUD>();
        }
    }

    /// <summary>Normaliza el tamaño y centra la malla del modelo en (0,0,0) para evitar desfases de pivote.</summary>
    private static void NormalizeAndCenterModel(GameObject model, float targetSize)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }

        float maxSide = Mathf.Max(combined.size.x, combined.size.y, combined.size.z);
        if (maxSide > 0.0001f)
        {
            model.transform.localScale *= targetSize / maxSide;
        }

        // Recalculamos bounds tras escalar y desplazamos para que el centro quede en el origen del prefab.
        combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }
        model.transform.position -= combined.center;
    }

    private static void DisableComponents<T>(GameObject root) where T : Component
    {
        foreach (T component in root.GetComponentsInChildren<T>(includeInactive: true))
        {
            if (component is Behaviour behaviour)
            {
                behaviour.enabled = false;
            }
            else if (component is Collider collider)
            {
                collider.enabled = false;
            }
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
