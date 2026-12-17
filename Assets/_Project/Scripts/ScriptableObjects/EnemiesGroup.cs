using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Enemy/EnemiesGroup", fileName = "EnemiesGroup")]
public class EnemiesGroup : ScriptableObject
{
    public List<EnemyProperties> enemies;
}