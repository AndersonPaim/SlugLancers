using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Player/HeroProperties", fileName = "HeroProperties")]
public class HeroProperties : CombatantProperties
{
    public ActionProperties supportAction;
    public ActionProperties classAction;
}