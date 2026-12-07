using UnityEngine;
using UnityEngine.UI;

public class ActionSlot : MonoBehaviour
{
    [SerializeField] private Image _cooldownProgress;

    public ActionProperties Action;
    public float RemainingTicks { get; private set; }
    public bool IsReady => RemainingTicks <= 0;

    public void Initialize(ActionProperties action)
    {
        Action = action;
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