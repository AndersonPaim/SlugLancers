
using System.Collections.Generic;
using UnityEngine;
 
public enum CombatTags
{
    Deflective, Dazing, Defensive, Breaching, Multihit, Serrated
}
 
public enum DamageTypes
{
    Slashing, Piercing, Crushing, Acidic, Saline, Divine, Arcane, Healing, Bleeding, Defense
}
 
[CreateAssetMenu(menuName = "ScriptableObjects/Actions/ActionProperties", fileName = "ActionProperties")]
public class ActionProperties : ScriptableObject
{
    public string id;
    public List<CombatTag> combatTags = new();
    public List<DamageTypes> damageTypes = new();
    public float damage;
    public int cooldown;
    public float critChance;
    public string displayName;
    public Sprite icon;
 
    [Header("Slashing")]
    [Min(0f)] public float maxDistance = 600f;
}
 