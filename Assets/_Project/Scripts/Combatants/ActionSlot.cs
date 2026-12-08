using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ActionSlot : MonoBehaviour
{
    [SerializeField] private Image _cooldownProgress;
    [SerializeField] private Image _actionIcon;
    [SerializeField] private TextMeshProUGUI _inputText;

    public ActionProperties Action;
    public float RemainingTicks { get; private set; }
    public bool IsReady => RemainingTicks <= 0;

    public void Initialize(ActionProperties action, int index)
    {
        Action = action;

        if (InputManager.Instance)
        {
            _inputText.text = InputManager.Instance.GetKeyLabel(index);
        }

        if (action.icon != null)
        {
            _actionIcon.sprite = action.icon;
        }
    }

    public void StartCooldown() => RemainingTicks = Action.cooldown;

    public void Tick(float speed = 1f)
    {
        if (RemainingTicks > 0)
        {
            RemainingTicks -= speed;
        }
        Debug.Log("UPDATE TICK: " + RemainingTicks);
        _cooldownProgress.fillAmount = Action.cooldown > 0 ? RemainingTicks / Action.cooldown : 0f;
    }
}