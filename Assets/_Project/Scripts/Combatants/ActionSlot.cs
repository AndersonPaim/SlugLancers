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

    public void Initialize(ActionProperties action, string key)
    {
        Action = action;
        _inputText.text = key;

        if (action.icon != null)
        {
            _actionIcon.sprite = action.icon;
        }
    }

    public void StartCooldown()
    {
        if (CombatManager.Instance.RemoveSkillCooldowns) ResetCooldown();
        else RemainingTicks = Action.cooldown;
    }

    public void ResetCooldown()
    {
        RemainingTicks = 0f;
        _cooldownProgress.fillAmount = 0f;
    }

    public void Tick(float speed = 1f)
    {
        if (RemainingTicks > 0)
        {
            RemainingTicks -= speed;
        }

        _cooldownProgress.fillAmount = Action.cooldown > 0 ? RemainingTicks / Action.cooldown : 0f;
    }
}