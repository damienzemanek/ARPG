using System;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

public class DetectorTrigger : Detector
{
    public override DetectorType type => DetectorType.Trigger;
    public TagRequirement tagRequirement;
    
    public void OnTriggerEnter(Collider other)
    {
        if (!enter) return;
        if (tagRequirement.NotMet(other)) return;
        Detect(other.gameObject);
    }
    
    public void OnTriggerExit(Collider other)
    {
        if (tagRequirement.NotMet(other)) return;
        LoseDetect(other.gameObject);
    }
    
    public void OnTriggerStay(Collider other)
    {
        if(!stay) return;
        if(tagRequirement.NotMet(other)) return;
        Detecting(other.gameObject);
    }
    
    public override bool IsDetected(GameObject go) => detections.Any(d => d == go);

}