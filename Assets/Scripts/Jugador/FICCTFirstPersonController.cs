
using UnityEngine;

/// <summary>
/// Controlador en primera persona para recorrer el edificio FICCT.
/// Movimiento con teclado, mirada con mouse y colisiones físicas.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FICCTFirstPersonController : MonoBehaviour
{
    [Header("Camara")]
    [SerializeField] private Camera playerCamera;
    [Header("Camara")]
[SerializeField, Range(0.2f, 3f)]
private float mouseSensitivity = 0.8f;

[SerializeField, Range(0.01f, 0.15f)]
private float mouseSmoothTime = 0.045f;

private Vector2 currentMouseDelta;
private Vector2 mouseSmoothVelocity;

    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 4.5f;
    [SerializeField] private float gravity = -20f;

    [Header("Escaleras")]
    [SerializeField] private float stepOffset = 0.20f;
    [SerializeField] private float slopeLimit = 45f;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;
    private bool cursorLocked;
    private float nextCollisionLogTime;
    private string lastCollisionName;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Dimensiones del cuerpo del jugador
        controller.height = 1.8f;
        controller.radius = 0.25f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        // Configuración para superar pequeños escalones
        controller.stepOffset = stepOffset;
        controller.slopeLimit = slopeLimit;
        controller.skinWidth = 0.05f;
        controller.minMoveDistance = 0f;

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
            Debug.LogError("[FICCT] Falta asignar la cámara del jugador.");
    }

    private void Start()
    {
        LockCursor(true);
    }

    private void Update()
    {
        HandleCursor();
        HandleMouseLook();
        HandleMovement();
    }

    // Capturar o liberar el mouse
    private void HandleCursor()
    {
        if (Input.GetMouseButtonDown(0))
            LockCursor(true);

        if (Input.GetKeyDown(KeyCode.Escape))
            LockCursor(false);
    }

    private void LockCursor(bool locked)
    {
        cursorLocked = locked;

        Cursor.lockState = locked
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !locked;
    }

    // Mirar alrededor con el mouse
   
private void HandleMouseLook()
{
    if (!cursorLocked || playerCamera == null)
        return;

    // Capturar movimiento del mouse.
    Vector2 rawMouseDelta = new Vector2(
        Input.GetAxisRaw("Mouse X"),
        Input.GetAxisRaw("Mouse Y")
    );

    Vector2 targetMouseDelta =
        rawMouseDelta * mouseSensitivity;

    // Suavizar el movimiento de la camara.
    currentMouseDelta = Vector2.SmoothDamp(
        currentMouseDelta,
        targetMouseDelta,
        ref mouseSmoothVelocity,
        mouseSmoothTime,
        Mathf.Infinity,
        Time.unscaledDeltaTime
    );

    // Giro horizontal del jugador.
    transform.Rotate(
        Vector3.up * currentMouseDelta.x,
        Space.World
    );

    // Giro vertical de la camara.
    cameraPitch -= currentMouseDelta.y;
    cameraPitch = Mathf.Clamp(cameraPitch, -75f, 75f);

    playerCamera.transform.localRotation =
        Quaternion.Euler(cameraPitch, 0f, 0f);
}

    // Movimiento y gravedad
    private void HandleMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 direction =
            transform.right * horizontal +
            transform.forward * vertical;

        direction = Vector3.ClampMagnitude(direction, 1f);

        float speed = Input.GetKey(KeyCode.LeftShift)
            ? runSpeed
            : walkSpeed;

        Vector3 movement = direction * speed;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;
        movement.y = verticalVelocity;

        CollisionFlags collision = controller.Move(
            movement * Time.deltaTime
        );

        if ((collision & CollisionFlags.Below) != 0 &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
    }

private void OnControllerColliderHit(ControllerColliderHit hit)
{
    // Ignorar contactos con superficies horizontales.
    if (hit.normal.y > 0.5f)
        return;

    if (hit.collider == null)
        return;

    // Evitar repetir constantemente el mismo mensaje.
    if (hit.collider.name == lastCollisionName &&
        Time.time < nextCollisionLogTime)
        return;

    lastCollisionName = hit.collider.name;
    nextCollisionLogTime = Time.time + 0.35f;

    Debug.Log(
        "[FICCT-BLOQUEO] Objeto: " + hit.collider.name +
        " | Posicion jugador: " + transform.position +
        " | Punto de contacto: " + hit.point +
        " | Normal: " + hit.normal
    );
}

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
