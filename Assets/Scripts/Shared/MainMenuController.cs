using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

// =====================================================================
//  MainMenuController.cs — Funcionalidad del menú en tu Canvas de Unity
// ---------------------------------------------------------------------
//  Solo gestiona la lógica (NO modifica posiciones ni colores de tu UI).
//  Detecta automáticamente tus objetos por nombre dentro de MenuCanvas:
//    MainPanel     : Btn_Iniciar, Btn_Ajustes, Btn_Salir
//    SettingsPanel :
//      · Volumen          (Slider)
//      · Sensibilidad     (Slider)
//      · Calidad          (TMP_Dropdown — se rellena solo con las calidades de Unity)
//      · PantallaCompleta (Toggle / checkbox)
//      · Volver           (Button)
// =====================================================================

/// <summary>Conecta y gestiona la funcionalidad de MenuCanvas sin alterar tu diseño visual.</summary>
public class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }
    public static bool IsMenuOpen => Instance != null && Instance.isOpen;

    private const string PrefVolume = "OR_Volume";
    private const string PrefSensitivity = "OR_Sensitivity";
    private const string PrefQuality = "OR_Quality";
    private const string PrefFullscreen = "OR_Fullscreen";

    [Header("Paneles del Canvas (opcional: se buscan solos por nombre)")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Controles de Ajustes (opcional: se buscan solos por nombre)")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Referencias del juego")]
    [SerializeField] private PivotCamera pivotCamera;

    private Button btnIniciar;
    private Button btnAjustes;
    private Button btnSalir;
    private Button btnVolver;

    private bool isOpen;
    private System.Action onSettingsClosedCallback;

    private void Awake()
    {
        Instance = this;

        if (pivotCamera == null)
            pivotCamera = FindFirstObjectByType<PivotCamera>();

        EnsureInputSystemUI();
        AutoBindSceneUI();
        PopulateQualityDropdown();
        WireEvents();
    }

    private void Start()
    {
        LoadSavedSettings();
        OpenMenu();
    }

    // ───────────── AUTO-DETECCIÓN Y ENLACE ─────────────

    private void EnsureInputSystemUI()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es == null) return;

        if (es.GetComponent<InputSystemUIInputModule>() == null)
        {
            StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null) Destroy(legacy);
            es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void AutoBindSceneUI()
    {
        if (mainPanel == null) mainPanel = FindChildByName("MainPanel");
        if (settingsPanel == null) settingsPanel = FindChildByName("SettingsPanel");

        btnIniciar = FindComponentInChild<Button>("Btn_Iniciar");
        btnAjustes = FindComponentInChild<Button>("Btn_Ajustes");
        btnSalir = FindComponentInChild<Button>("Btn_Salir");
        btnVolver = FindComponentInChild<Button>("Volver");

        if (volumeSlider == null) volumeSlider = FindComponentInChild<Slider>("Volumen");
        if (sensitivitySlider == null) sensitivitySlider = FindComponentInChild<Slider>("Sensibilidad");
        if (qualityDropdown == null) qualityDropdown = FindComponentInChild<TMP_Dropdown>("Calidad");
        if (fullscreenToggle == null) fullscreenToggle = FindComponentInChild<Toggle>("PantallaCompleta");
    }

    /// <summary>Rellena el desplegable Calidad con los niveles configurados en Unity QualitySettings.</summary>
    private void PopulateQualityDropdown()
    {
        if (qualityDropdown == null || QualitySettings.names.Length == 0) return;

        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
    }

    private void WireEvents()
    {
        BindButton(btnIniciar, StartGame);
        BindButton(btnAjustes, OpenSettings);
        BindButton(btnSalir, QuitGame);
        BindButton(btnVolver, CloseSettings);

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.onValueChanged.RemoveAllListeners();
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.05f;
            sensitivitySlider.maxValue = 0.50f;
            sensitivitySlider.onValueChanged.RemoveAllListeners();
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.onValueChanged.RemoveAllListeners();
            qualityDropdown.onValueChanged.AddListener(SetQuality);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveAllListeners();
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
    }

    private static void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private GameObject FindChildByName(string childName)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(includeInactive: true))
            if (t.name == childName) return t.gameObject;
        return null;
    }

    private T FindComponentInChild<T>(string childName) where T : Component
    {
        GameObject obj = FindChildByName(childName);
        return obj != null ? obj.GetComponent<T>() : null;
    }

    // ───────────── BOTONES PRINCIPALES ─────────────

    public void OpenMenu()
    {
        isOpen = true;
        if (mainPanel != null) mainPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pivotCamera != null) pivotCamera.enabled = false;
    }

    public void StartGame()
    {
        isOpen = false;
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (pivotCamera != null) pivotCamera.enabled = true;
    }

    /// <summary>Abre tu SettingsPanel desde el menú de Pausa; al pulsar Volver ejecuta el callback.</summary>
    public void OpenSettingsFromPause(System.Action onClosed)
    {
        isOpen = true;
        onSettingsClosedCallback = onClosed;
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (pivotCamera != null) pivotCamera.enabled = false;
    }

    public void OpenSettings()
    {
        onSettingsClosedCallback = null;
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (onSettingsClosedCallback != null)
        {
            isOpen = false;
            System.Action callback = onSettingsClosedCallback;
            onSettingsClosedCallback = null;
            callback.Invoke();
            return;
        }

        if (mainPanel != null) mainPanel.SetActive(true);
    }

    public void QuitGame()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ───────────── AJUSTES ─────────────

    public void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefVolume, AudioListener.volume);
    }

    public void SetSensitivity(float value)
    {
        if (pivotCamera != null) pivotCamera.Sensibilidad = value;
        PlayerPrefs.SetFloat(PrefSensitivity, value);
    }

    /// <summary>Desplegable Calidad (TMP_Dropdown): aplica el nivel elegido.</summary>
    public void SetQuality(int qualityIndex)
    {
        int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
        int clamped = Mathf.Clamp(qualityIndex, 0, maxQ);
        QualitySettings.SetQualityLevel(clamped, applyExpensiveChanges: true);
        PlayerPrefs.SetInt(PrefQuality, clamped);
    }

    /// <summary>Checkbox Pantalla Completa (Toggle): activa o desactiva pantalla completa.</summary>
    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt(PrefFullscreen, isFullscreen ? 1 : 0);
    }

    private void LoadSavedSettings()
    {
        float vol = PlayerPrefs.GetFloat(PrefVolume, 1f);
        AudioListener.volume = vol;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);

        float sens = PlayerPrefs.GetFloat(PrefSensitivity, pivotCamera != null ? pivotCamera.Sensibilidad : 0.15f);
        if (pivotCamera != null) pivotCamera.Sensibilidad = sens;
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);

        int maxQ = Mathf.Max(0, QualitySettings.names.Length - 1);
        int savedQuality = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality, QualitySettings.GetQualityLevel()), 0, maxQ);
        QualitySettings.SetQualityLevel(savedQuality, applyExpensiveChanges: true);
        if (qualityDropdown != null)
        {
            qualityDropdown.SetValueWithoutNotify(savedQuality);
            qualityDropdown.RefreshShownValue();
        }

        bool fs = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        Screen.fullScreen = fs;
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fs);
    }
}
