using System;
using UnityEngine;



[Serializable]
public abstract class PredicateSO : SO_MethodVTable
{
    public abstract bool Evaluate();
}