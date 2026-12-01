using UnityEngine;

namespace Tartarus.Combat
{
    [RequireComponent(typeof(CharacterController))]
    public class FPSController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float walkSpeed = 5.0f;
        [SerializeField] private float runSpeed = 8.2f;
        [SerializeField] private float crouchSpeed = 2.6f;
        [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -19.62f;

        [Header("Crouch Settings")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.0f;
        [SerializeField] private float standingCameraY = 1.6f;
        [SerializeField] private float crouchCameraY = 0.95f;
        [SerializeField] private float crouchTransitionSpeed = 10.0f;

        [Header("Look Settings")]
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private Transform cameraHolder;

        private CharacterController controller;
        private Vector3 velocity;
        private float pitch = 0f;
        private float recoilPitchOffset = 0f;
        private bool isGrounded;
        private bool crouchToggled;
        private float ignoreLookUntil;
        private bool wasCursorLocked;

        public Transform CameraHolder => cameraHolder;
        public CharacterController Controller => controller;
        public Vector2 MoveInput { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsGrounded => isGrounded;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraHolder == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraHolder = cam.transform.parent != null && cam.transform.parent != transform
                    ? cam.transform.parent
                    : cam.transform;
            }
        }

        private void Start()
        {
            pitch = 0f;
            if (cameraHolder != null)
            {
                cameraHolder.localRotation = Quaternion.identity;
            }
            LockCursorAndResetDelta();
        }

        private void LockCursorAndResetDelta()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            wasCursorLocked = true;
            // Ignore initial cursor-warp mouse delta spikes when Play Mode starts or Game View regains focus
            ignoreLookUntil = Time.unscaledTime + 0.15f;
        }

        private void Update()
        {
            HandleLook();
            HandleCrouchInput();
            HandleMovement();
            UpdateCrouchHeight();
        }

        private void HandleLook()
        {
            // Re-lock cursor cleanly if user clicked back into Game View after pressing Esc
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                wasCursorLocked = false;
                if (Input.GetMouseButtonDown(0))
                {
                    LockCursorAndResetDelta();
                }
                return;
            }

            if (!wasCursorLocked)
            {
                LockCursorAndResetDelta();
                return;
            }

            if (Time.unscaledTime < ignoreLookUntil)
            {
                return;
            }

            float mouseX = Mathf.Clamp(Input.GetAxisRaw("Mouse X") * mouseSensitivity, -15f, 15f);
            float mouseY = Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * mouseSensitivity, -15f, 15f);

            pitch -= mouseY;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
            recoilPitchOffset = Mathf.Lerp(recoilPitchOffset, 0f, Time.deltaTime * 10f);

            if (cameraHolder != null)
            {
                float finalPitch = Mathf.Clamp(pitch + recoilPitchOffset, -85f, 85f);
                cameraHolder.localRotation = Quaternion.Euler(finalPitch, 0f, 0f);
            }
            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleCrouchInput()
        {
            // Support both C (toggle) and LeftControl (hold)
            if (Input.GetKeyDown(KeyCode.C))
            {
                if (crouchToggled)
                {
                    if (CanStandUp()) crouchToggled = false;
                }
                else
                {
                    crouchToggled = true;
                }
            }

            bool holdCrouch = Input.GetKey(KeyCode.LeftControl);
            bool wantsCrouch = crouchToggled || holdCrouch;

            if (!wantsCrouch && IsCrouching && !CanStandUp())
            {
                wantsCrouch = true;
            }

            IsCrouching = wantsCrouch;
        }

        private void HandleMovement()
        {
            isGrounded = controller.isGrounded;
            if (isGrounded && velocity.y < 0f)
            {
                velocity.y = -2f;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            MoveInput = new Vector2(horizontal, vertical);

            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) && vertical > 0.1f && !Input.GetMouseButton(1);
            if (wantsSprint && IsCrouching && CanStandUp())
            {
                crouchToggled = false;
                IsCrouching = false;
            }

            IsRunning = wantsSprint && !IsCrouching && isGrounded;

            float currentSpeed = IsCrouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed);
            Vector3 move = (transform.right * horizontal + transform.forward * vertical).normalized;
            controller.Move(move * currentSpeed * Time.deltaTime);

            bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump");
            if (jumpPressed && isGrounded)
            {
                if (IsCrouching)
                {
                    if (CanStandUp())
                    {
                        crouchToggled = false;
                        IsCrouching = false;
                    }
                }
                else
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                }
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }

        private void UpdateCrouchHeight()
        {
            float targetHeight = IsCrouching ? crouchHeight : standingHeight;
            float newHeight = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
            controller.height = newHeight;
            controller.center = new Vector3(0f, newHeight * 0.5f, 0f);

            if (cameraHolder != null)
            {
                float targetCamY = IsCrouching ? crouchCameraY : standingCameraY;
                Vector3 camPos = cameraHolder.localPosition;
                camPos.y = Mathf.Lerp(camPos.y, targetCamY, Time.deltaTime * crouchTransitionSpeed);
                cameraHolder.localPosition = camPos;
            }
        }

        private bool CanStandUp()
        {
            float checkDistance = standingHeight - controller.height;
            if (checkDistance <= 0.02f) return true;

            Vector3 origin = transform.position + Vector3.up * (controller.height - controller.radius);
            return !Physics.SphereCast(origin, controller.radius * 0.9f, Vector3.up, out _, checkDistance + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        }

        public void AddRecoilPitch(float recoilAmount)
        {
            if (!enabled) return;
            recoilPitchOffset = Mathf.Clamp(recoilPitchOffset - recoilAmount * 0.65f, -5.0f, 5.0f);
        }
    }
}
