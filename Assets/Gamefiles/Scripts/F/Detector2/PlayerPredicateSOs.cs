using System;
using UnityEngine;

[Serializable, CreateAssetMenu(fileName = "PlayerPredicateSOs", menuName = "ARPG/SO/PredicateSOs/Player")]
public class PlayerPredicateSOs : PredicateSO
{
    public bool isMoving;
    
    public bool PlayerIsMoving() => PlayerInstance.Instance.inputReader.receiver.sm.layers[0].currentState == (int)PlayerStates.Walk;

    public override bool Evaluate()
    {
        if (isMoving) return PlayerIsMoving();
        return true;
    }
}