using UnityEngine;
using UnityEngine.UI;

public class StatusEffectSlot : MonoBehaviour
{
    [SerializeField] private Image _cooldownProgress;
    [SerializeField] private Image _icon;

    public Effect Effect { get; private set; }

    public void Initialize(Effect effect, Sprite icon)
    {
        Effect = effect;
        _icon.sprite = icon;
        _icon.enabled = icon != null;
        Refresh();
    }

    public void Refresh()
    {
        _cooldownProgress.fillAmount = Effect.TotalTicks > 0
            ? Effect.TicksLeft / (float)Effect.TotalTicks
            : 0f;
    }
}