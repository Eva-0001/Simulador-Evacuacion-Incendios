using UnityEngine;

namespace FICCT.Edificio
{
    /// <summary>
    /// Controla la apertura y cierre animado de un par de puertas corredizas de ascensor
    /// por piso, con soporte para llamado por proximidad/interaccion e indicador de estado.
    /// </summary>
    public class FICCTElevatorDoorController : MonoBehaviour
    {
        [Header("Puertas corredizas")]
        [SerializeField] private Transform leftLeaf;
        [SerializeField] private Transform rightLeaf;
        [SerializeField] private Vector3 slideAxis = Vector3.right;
        [SerializeField] private float openDistance = 0.52f;
        [SerializeField] private float slideSpeed = 1.6f;

        [Header("Comportamiento")]
        [SerializeField] private bool startOpen = false;
        [SerializeField] private float autoCloseDelay = 4.5f;
        [SerializeField] private float triggerDistance = 2.6f;

        private Vector3 leftClosedPos;
        private Vector3 rightClosedPos;
        private bool isOpen;
        private float openProgress;
        private float closeTimer;
        private Transform playerTransform;

        public void Configure(Transform left, Transform right, Vector3 axis, float distance, bool openByDefault = false)
        {
            leftLeaf = left;
            rightLeaf = right;
            slideAxis = axis.normalized;
            openDistance = distance;
            startOpen = openByDefault;
        }

        private void Awake()
        {
            if (leftLeaf != null) leftClosedPos = leftLeaf.localPosition;
            if (rightLeaf != null) rightClosedPos = rightLeaf.localPosition;
            isOpen = startOpen;
            openProgress = startOpen ? 1f : 0f;
            ApplyDoorPositions();
        }

        private void Update()
        {
            if (playerTransform == null && Camera.main != null)
                playerTransform = Camera.main.transform;

            if (playerTransform != null)
            {
                Vector3 delta = playerTransform.position - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude <= triggerDistance * triggerDistance &&
                    Mathf.Abs(playerTransform.position.y - transform.position.y) < 2.5f)
                {
                    RequestOpen();
                }
            }

            if (isOpen && autoCloseDelay > 0f)
            {
                closeTimer -= Time.deltaTime;
                if (closeTimer <= 0f) isOpen = false;
            }

            float target = isOpen ? 1f : 0f;
            if (!Mathf.Approximately(openProgress, target))
            {
                openProgress = Mathf.MoveTowards(openProgress, target, slideSpeed * Time.deltaTime);
                ApplyDoorPositions();
            }
        }

        public void RequestOpen()
        {
            isOpen = true;
            closeTimer = autoCloseDelay;
        }

        public void RequestClose()
        {
            isOpen = false;
        }

        private void ApplyDoorPositions()
        {
            Vector3 offset = slideAxis * (openDistance * openProgress);
            if (leftLeaf != null) leftLeaf.localPosition = leftClosedPos - offset;
            if (rightLeaf != null) rightLeaf.localPosition = rightClosedPos + offset;
        }
    }
}
