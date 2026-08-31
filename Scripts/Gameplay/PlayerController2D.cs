using UnityEngine;
using UnityEngine.InputSystem;

// 사용법:
// 플레이어 GameObject에 붙입니다.
// PlayerInput의 Move/Interact 액션을 찾아 이동과 상호작용을 처리합니다.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(GameObjectInteractor))]
[RequireComponent(typeof(PlayerInventory))]
public class PlayerController2D : MonoBehaviour
{
    private const string MoveActionName = "Move";
    private const string InteractActionName = "Interact";

    [SerializeField] private float fallbackMoveSpeed = 4f;

    [SerializeField] private InputActionReference moveAction;

    [SerializeField] private InputActionReference interactAction;

    private Rigidbody2D rigidBody;
    private GameObjectInteractor interactor;
    private PlayerInventory inventory;
    private IStatProvider statProvider;
    private PlayerInput playerInput;
    private InputAction runtimeMoveAction;
    private InputAction runtimeInteractAction;
    private Vector2 moveInput;
    private Vector2 facingDirection = Vector2.down;

    public PlayerInventory Inventory => inventory;
    public Vector2 FacingDirection => facingDirection;

    public static PlayerController2D Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        rigidBody = GetComponent<Rigidbody2D>();
        interactor = GetComponent<GameObjectInteractor>();
        inventory = GetComponent<PlayerInventory>();
        statProvider = GetComponent<IStatProvider>();
        playerInput = GetComponent<PlayerInput>();

        rigidBody.gravityScale = 0f;
        rigidBody.freezeRotation = true;

        runtimeMoveAction = ResolveAction(moveAction, MoveActionName);
        runtimeInteractAction = ResolveAction(interactAction, InteractActionName);
    }

    private void OnEnable()
    {
        if (runtimeMoveAction == null)
        {
            runtimeMoveAction = ResolveAction(moveAction, MoveActionName);
        }

        if (runtimeInteractAction == null)
        {
            runtimeInteractAction = ResolveAction(interactAction, InteractActionName);
        }

        runtimeMoveAction?.Enable();

        if (runtimeInteractAction != null)
        {
            runtimeInteractAction.performed += OnInteractPerformed;
            runtimeInteractAction.Enable();
        }
    }

    private void OnDisable()
    {
        runtimeMoveAction?.Disable();

        if (runtimeInteractAction != null)
        {
            runtimeInteractAction.performed -= OnInteractPerformed;
            runtimeInteractAction.Disable();
        }
    }

    private void Update()
    {
        ReadMovementInput();
    }

    private void FixedUpdate()
    {
        float moveSpeed = statProvider != null ? statProvider.MoveSpeed : fallbackMoveSpeed;
        rigidBody.MovePosition(rigidBody.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    private void ReadMovementInput()
    {
        Vector2 input = runtimeMoveAction != null
            ? runtimeMoveAction.ReadValue<Vector2>()
            : Vector2.zero;

        if (input.sqrMagnitude > 1f)
        {
            input.Normalize();
        }

        moveInput = input;

        if (moveInput.sqrMagnitude > 0f)
        {
            facingDirection = moveInput.normalized;
        }
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        interactor.TryInteract();
    }

    private InputAction ResolveAction(InputActionReference actionReference, string actionName)
    {
        if (actionReference != null && actionReference.action != null)
        {
            return actionReference.action;
        }

        if (playerInput != null && playerInput.actions != null)
        {
            return playerInput.actions.FindAction(actionName, false);
        }

        return null;
    }
}
