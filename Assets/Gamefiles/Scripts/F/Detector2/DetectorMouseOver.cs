using UnityEngine;

public class DetectorMouseOver : Detector
{
    public override DetectorType type => DetectorType.MouseOver;
    
    void OnMouseEnter()
    {
        if (!enter) return;
        Detect(gameObject);
    }
    
    void OnMouseExit()
    {
        LoseDetect(gameObject);
    }

    public void OnMouseOver()
    {
        if (!stay) return;
        Detect(gameObject);
    }

    // Mouse overs are only checking for one object being moused over, which is ALWAYS this object (the detector)
    public override bool IsDetected(GameObject go) => detections.Count > 0;

}