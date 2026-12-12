using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    // ───────────── VARIABLES ─────────────

    // Velocidad al andar, velocidad al correr y fuerza del salto (se ajustan en el Inspector)
    public float velocity;
    public float jumpForce;
    public float velocityRun;


    // El objeto que gira con el ratón; lo usamos para saber hacia dónde es "delante"
    public GameObject pivotCamera;
    public CameraPlayer cameraPlayer;
    public Inventory inventory;

    private Rigidbody rb;
    private Collider col;

    // Las teclas de movimiento (WASD) convertidas en un par de números
    private Vector2 moveInput;

    // Dice si ahora mismo tenemos pulsado el botón de correr
    private bool isRun;

    private GameObject objectInteract;
    private GameObject equipItem;


    // ───────────── CICLO DE VIDA ─────────────

    void Awake()
    {
        // Cogemos los componentes del propio personaje una sola vez al empezar
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    void OnEnable()
    {
        cameraPlayer.seeEvent += detectObject;
        cameraPlayer.unSeeEvent += unDetectObject;
    }

    void OnDisable()
    {
        cameraPlayer.seeEvent -= detectObject;
        cameraPlayer.unSeeEvent -= unDetectObject;
    }

    public void FixedUpdate()
    {
        Vector3 direction;

        // Sacamos hacia dónde mira la cámara, pero sin la parte de arriba/abajo
        // para que el personaje no intente volar ni hundirse en el suelo
        Vector3 forward = pivotCamera.transform.forward; forward.y = 0; forward.Normalize();
        Vector3 right = pivotCamera.transform.right; right.y = 0; right.Normalize();

        // W/S nos mueven hacia delante o atrás de la cámara, A/D hacia los lados
        direction = forward * moveInput.y + right * moveInput.x;

        // Elegimos la velocidad según si estamos corriendo o andando
        float speed = isRun ? velocityRun : velocity;
        Vector3 vel = direction * speed;

        // Mantenemos la velocidad vertical tal cual, para no romper la gravedad ni el salto
        vel.y = rb.linearVelocity.y;
        rb.linearVelocity = vel;
    }


    // ───────────── INPUT ─────────────

    // El Input System llama a esto cada vez que pulsamos o soltamos WASD
    public void OnMove(InputAction.CallbackContext context)
    {
        // Solo guardamos el valor; el movimiento real se hace en FixedUpdate
        // Al soltar las teclas el valor vuelve solo a (0, 0)
        moveInput = context.ReadValue<Vector2>();
    }

    // Se llama al pulsar o soltar Shift
    public void OnRun(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            // Shift pulsado: corremos
            isRun = true;
        }
        else
        {
            // Shift soltado: volvemos a andar
            isRun = false;
        }
    }

    // Se llama al pulsar Espacio
    public void OnJump(InputAction.CallbackContext context)
    {
        // Solo saltamos si la tecla se ha pulsado Y estamos tocando el suelo
        if (context.performed && inGround())
        {
            // Un empujón hacia arriba de golpe
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed && objectInteract != null)
        {
            Debug.Log("Interactúo con: " + objectInteract.name);
            if (objectInteract.CompareTag("Objeto"))
            {
                pickObject();

            }
        }
    }


    // ───────────── EVENTOS DE LA CÁMARA ─────────────

    public void detectObject(GameObject obj)
    {
        objectInteract = obj;
    }

    public void unDetectObject()
    {
        objectInteract = null;
    }


    // ───────────── COMPROBACIONES ─────────────

    // Comprueba si hay suelo justo debajo de los pies
    bool inGround()
    {
        // Lanzamos un rayo hacia abajo desde un poquito por encima de los pies
        // (si lo lanzáramos desde fuera del collider, podría empezar dentro del suelo y no detectarlo)
        Vector3 origin = new Vector3(col.bounds.center.x, col.bounds.min.y + 0.1f, col.bounds.center.z);

        // Si el rayo toca algo en 0.3 de distancia, estamos en el suelo
        return Physics.Raycast(origin, Vector3.down, 0.3f);
    }


    // ----------- Acciones -----------------

    public void pickObject()
    {
        // 1. Del objeto real que vemos, cogemos su componente con los datos
        Item pickup = objectInteract.GetComponent<Item>();

        if (pickup != null)
        {
            // 2. Le pasamos su ItemData al inventario
            if (inventory.pickObject(pickup.data))
            {
                // 3. Si se guardó, quitamos el objeto del mundo
                Destroy(objectInteract);
                objectInteract = null;
            }
        }
    }

    public void OnChangeTool(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        float scroll = context.ReadValue<float>();

        if (scroll > 0)
        {
            inventory.OnChangeToolUp();
        }
        else if (scroll < 0)
        {
            inventory.OnChangeToolDown();
        }
    }
}