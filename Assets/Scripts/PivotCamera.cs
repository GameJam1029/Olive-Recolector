using UnityEngine;
using UnityEngine.InputSystem;

public class PivotCamera : MonoBehaviour
{
    // Qué tan rápido gira la cámara con el ratón (más alto = más sensible)
    [SerializeField] private float sensibilidad = 0.15f;

    public float Sensibilidad
    {
        get => sensibilidad;
        set => sensibilidad = Mathf.Clamp(value, 0.02f, 1f);
    }

    // Guardamos hacia dónde estamos mirando: X es arriba/abajo, Y es izquierda/derecha
    private float rotacionX = 0f;
    private float rotacionY = 0f;

    void Start()
    {
        // Escondemos el cursor y lo dejamos fijo en el centro de la pantalla
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // Si no hay ratón conectado, no hacemos nada
        if (Mouse.current == null) return;

        // Leemos cuánto se ha movido el ratón desde el último frame
        Vector2 deltaRaton = Mouse.current.delta.ReadValue();

        // Mover el ratón a los lados gira la cámara a los lados
        rotacionY += deltaRaton.x * sensibilidad;

        // Mover el ratón arriba mira hacia arriba (por eso se resta: en Unity un X negativo es mirar arriba)
        rotacionX -= deltaRaton.y * sensibilidad;

        // Limitamos para no poder dar la vuelta mirando hacia arriba o hacia abajo
        rotacionX = Mathf.Clamp(rotacionX, -90f, 90f);

        // Aplicamos la rotación en los ejes X e Y (Z queda en 0 para no ladear la cabeza)
        transform.localRotation = Quaternion.Euler(rotacionX, rotacionY, 0f);
    }
}