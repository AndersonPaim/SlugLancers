using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ActionBg : MonoBehaviour
{
    [SerializeField] private Image _background;
    [SerializeField] private Image _inputIcon;
    [SerializeField] private Transform _actionPos;
    [SerializeField] private List<Sprite> _inputIconSprites;
    
    public Transform ActionPos => _actionPos;
    public Image Background => _background;

    public void Initialize(int index, ClassColors classColors)
    {
        _inputIcon.sprite = _inputIconSprites[index];
        _background.color = classColors.ClassColor;
        _background.sprite = classColors.ClassSprite;
    }
}
