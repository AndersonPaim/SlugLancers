using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }
    
    [SerializeField] private InputActionReference[] _actionsActionsInputs;
    [SerializeField] private InputActionReference[] _consumablesInputs;
    
    public event Action<int> OnActionButtonPressed;
    public event Action<int> OnResourceButtonPressed;

    private Action<InputAction.CallbackContext>[] _actionHandlers;
    private Action<InputAction.CallbackContext>[] _resourceHandlers;
    
    public string GetKeyLabel(int index)
    {
        return GetLabel(_actionsActionsInputs, index);
    }
    
    public string GetResourceKeyLabel(int index)
    {
        return GetLabel(_consumablesInputs, index);
    }

    private static string GetLabel(InputActionReference[] inputs, int index)
    {
        if (inputs == null || index < 0 || index >= inputs.Length || inputs[index] == null) return "";

        return inputs[index].action.GetBindingDisplayString(
            InputBinding.DisplayStringOptions.DontIncludeInteractions);
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        _actionHandlers = Subscribe(_actionsActionsInputs, index => OnActionButtonPressed?.Invoke(index));
        _resourceHandlers = Subscribe(_consumablesInputs, index => OnResourceButtonPressed?.Invoke(index));
    }

    private void OnDisable()
    {
        Unsubscribe(_actionsActionsInputs, _actionHandlers);
        Unsubscribe(_consumablesInputs, _resourceHandlers);

        _actionHandlers = null;
        _resourceHandlers = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private static Action<InputAction.CallbackContext>[] Subscribe(InputActionReference[] inputs, Action<int> callback)
    {
        if (inputs == null) return null;

        Action<InputAction.CallbackContext>[] handlers = new Action<InputAction.CallbackContext>[inputs.Length];

        for (int i = 0; i < inputs.Length; i++)
        {
            if (inputs[i] == null) continue;

            int index = i;
            handlers[i] = _ => callback(index);

            InputAction action = inputs[i].action;
            action.performed += handlers[i];
            action.Enable();
        }

        return handlers;
    }

    private static void Unsubscribe(InputActionReference[] inputs, Action<InputAction.CallbackContext>[] handlers)
    {
        if (inputs == null || handlers == null) return;

        for (int i = 0; i < inputs.Length; i++)
        {
            if (inputs[i] == null || handlers[i] == null) continue;

            InputAction action = inputs[i].action;
            action.performed -= handlers[i];
            action.Disable();
        }
    }
}