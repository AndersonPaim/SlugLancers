using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Doors/DoorProperties", fileName = "DoorProperties")]
public class DoorProperties : ScriptableObject
{
    public string id;
    public string displayName;

    [Header("Status")]
    [Min(1)] public int hp = 30;

    [Header("Visual")]
    public Sprite image;

    public CombatModifiers combatModifiers;
}