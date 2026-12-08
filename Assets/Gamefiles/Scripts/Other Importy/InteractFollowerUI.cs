using UnityEngine;

public class InteractFollowerUI : MonoBehaviour
{
    public GameObject closeDisplay;
    public GameObject farDisplay;

    public void IsNotBeingLookedAt()
    {
        farDisplay.SetActive(true);
        closeDisplay.SetActive(false);
    }
    
    public void IsBeingLookedAt()
    {
        farDisplay.SetActive(false);
        closeDisplay.SetActive(true);
    }
}
