using System;
using UnityEngine;

public class MaterialAlteration : MonoBehaviour
{
    [SerializeField] public Renderer obj;
    public string enableProp = "_EnableOutline";
    public void EnableMat(int i) => obj.materials[i].SetFloat(enableProp, 1);
    public void DisableMat(int i) => obj.materials[i].SetFloat(enableProp, 0);
}