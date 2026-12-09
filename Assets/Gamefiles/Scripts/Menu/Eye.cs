using UnityEngine;

public class Eye : MonoBehaviour
{
    public float maxXYDelta;
    public Vector3 startLocalPos;

    public Transform targ;
    
    void Start()
    {
        startLocalPos = transform.localPosition;
    }
    
    void Update()
    {
        
    }
    
}
