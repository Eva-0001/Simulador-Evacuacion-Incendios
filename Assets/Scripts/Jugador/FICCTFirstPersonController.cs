
using System.Collections.Generic;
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

    [Header("Agachamiento")]
    [SerializeField] private KeyCode crouchKey = KeyCode.LeftControl;
    [SerializeField] private float standingHeight = 1.8f;
    [SerializeField] private float crouchHeight = 1.0f;
    [SerializeField] private float crouchCameraY = 0.85f;
    [SerializeField] private float crouchSpeed = 1.8f;
    [SerializeField] private float crouchTransitionSpeed = 10f;

    public bool IsCrouching { get; private set; }
    public bool ControlsEnabled { get; private set; } = true;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;
    private float standingCameraY;
    private bool cursorLocked;
    private readonly HashSet<EntityId> loggedCollisionIds = new HashSet<EntityId>();

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Dimensiones del cuerpo del jugador
        controller.height = standingHeight;
        controller.radius = 0.25f;
        controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);

        // Configuración para superar pequeños escalones
        controller.stepOffset = stepOffset;
        controller.slopeLimit = slopeLimit;
        controller.skinWidth = 0.05f;
        controller.minMoveDistance = 0f;

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
            Debug.LogError("[FICCT] Falta asignar la cámara del jugador.");
        else
            standingCameraY = playerCamera.transform.localPosition.y;
    }

    private void Start()
    {
        LockCursor(true);
    }

    private void Update()
    {
        if (!ControlsEnabled) return;

        HandleCursor();
        HandleMouseLook();
        HandleCrouch();
        HandleMovement();
    }

    public void SetControlsEnabled(bool enabled)
    {
        ControlsEnabled = enabled;
        if (!enabled)
        {
            currentMouseDelta = Vector2.zero;
            mouseSmoothVelocity = Vector2.zero;
            LockCursor(false);
        }
        else
        {
            LockCursor(true);
        }
    }

    public void ResetControllerState()
    {
        verticalVelocity = -2f;
        IsCrouching = false;
        if (controller != null)
        {
            controller.height = standingHeight;
            controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
        }
        if (playerCamera != null)
        {
            cameraPitch = 0f;
            Vector3 camPos = playerCamera.transform.localPosition;
            camPos.y = standingCameraY;
            playerCamera.transform.localPosition = camPos;
            playerCamera.transform.localRotation = Quaternion.identity;
        }
        SetControlsEnabled(true);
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

    // Agachamiento con Ctrl izquierdo y comprobación de espacio libre superior
    private void HandleCrouch()
    {
        bool wantsCrouch = Input.GetKey(crouchKey);
        if (wantsCrouch)
            IsCrouching = true;
        else if (IsCrouching && CanStandUp())
            IsCrouching = false;

        float targetHeight = IsCrouching ? crouchHeight : standingHeight;
        if (!Mathf.Approximately(controller.height, targetHeight))
        {
            controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
            if (Mathf.Abs(controller.height - targetHeight) < 0.005f)
                controller.height = targetHeight;

            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
        }

        if (playerCamera != null)
        {
            float targetCamY = IsCrouching ? crouchCameraY : standingCameraY;
            Vector3 camPos = playerCamera.transform.localPosition;
            if (!Mathf.Approximately(camPos.y, targetCamY))
            {
                camPos.y = Mathf.Lerp(camPos.y, targetCamY, crouchTransitionSpeed * Time.deltaTime);
                if (Mathf.Abs(camPos.y - targetCamY) < 0.005f)
                    camPos.y = targetCamY;
                playerCamera.transform.localPosition = camPos;
            }
        }
    }

    private bool CanStandUp()
    {
        float radius = controller.radius * 0.95f;
        Vector3 bottom = transform.position + Vector3.up * (crouchHeight - radius);
        Vector3 top = transform.position + Vector3.up * (standingHeight - radius);
        if (top.y <= bottom.y) return true;

        Collider[] hits = Physics.OverlapCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == controller || hits[i].transform.IsChildOf(transform))
                continue;
            return false;
        }
        return true;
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

        float speed = IsCrouching
            ? crouchSpeed
            : (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);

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

    // Conservar un registro útil por obstáculo sin llenar la consola cada frame.
    if (!loggedCollisionIds.Add(hit.collider.GetEntityId()))
        return;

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
