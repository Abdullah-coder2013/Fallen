using System;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerAttackSquare : MonoBehaviour
{
    public AttackDirection attackDirection;
    
    public enum AttackDirection
    {
        Up,
        Down,
        Left,
        Right
    }
}
