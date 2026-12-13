using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

public abstract class Detector : MonoBehaviour, IDetectionResponsive
{
    
    public enum DetectorType
    {
        Trigger,
        Collider,
        MouseOver,
        Raycast
    }
    


    public struct StayDetection
    {
        public GameObject detected;
        public float stayTimer;
    }
    
    public abstract DetectorType type { get; }
    public bool stay;
    public bool enter;
    [ShowIf("stay")] public float stayDetectionInterval = 0.5f;
    [ShowIf("stay")] [Range(0,1)] public float stayProcChance = 1f;
    [ShowIf("stay"), ReadOnly] public bool detectingInProgress = false;
    [ReadOnly] public List<GameObject> detections = new List<GameObject>();
    [ReadOnly, ShowIf("stay"), ShowInInspector, NonSerialized] public Dictionary<GameObject, StayDetection> stayDetections = new();
    
    DetectionGate gate;

    public List<PredicateSO> detectPredicates = new List<PredicateSO>();
    public Action<GameObject> OnDetect { get; set; }
    public Action<GameObject> OnUndetect { get; set; }
    public EmilEvent<GameObject> OnDetectINSP;
    public EmilEvent<GameObject> OnUndetectINSP;
    
    
    public void SetGate(DetectionGate gate) => this.gate = gate;
    
    protected void Detect(GameObject go)
    {
        if(detections.Any(d => d == go)) return;
        DetectingImpl(go);
    }

    void DetectingImpl(GameObject go)
    {
        foreach (var detectPredicate in detectPredicates)
            if (!detectPredicate.Evaluate())
            {
                Debug.Log("Detector " + name + " failed predicate " + detectPredicate.name);
                return;
            }
        
        Debug.Log("Detector " + name + " detected " + go.name);
        detections.Add(go);
        gate?.PartialDetect(go);
        OnDetect?.Invoke(go);
        OnDetectINSP?.Invoke(go);
    }
    
    protected void Detecting(GameObject go)
    {
        if (!stay) return;
        if (stayDetections.ContainsKey(go)) return;
        stayDetections[go] = new StayDetection {detected = go, stayTimer = stayDetectionInterval};
    }

    StayDetection[] stayDetectionCache = Array.Empty<StayDetection>();
    GameObject[] stayDetectionKeysCache = Array.Empty<GameObject>();

    protected virtual void Update()
    {
        if(!stay) return;

        if(stayDetectionCache.Length != stayDetections.Count)
        {
            stayDetectionCache = new StayDetection[stayDetections.Count];
            stayDetectionKeysCache = new GameObject[stayDetections.Count];
        }

        int i = 0;
        foreach (var pair in stayDetections)
        {
            stayDetectionKeysCache[i] = pair.Key;
            stayDetectionCache[i++] = pair.Value;
        }
        
        detectingInProgress = i > 0;

        for(int j = 0; j < i; j++)
        {
            var detection = stayDetectionCache[j];
            detection.stayTimer -= Time.deltaTime;

            if(detection.stayTimer <= 0)
            {
                if(UnityEngine.Random.value <= stayProcChance)
                    DetectingImpl(detection.detected);

                detection.stayTimer = stayDetectionInterval;
            }

            if(stayDetections.ContainsKey(stayDetectionKeysCache[j]))
                stayDetections[stayDetectionKeysCache[j]] = detection;
        }
    }

    protected void LoseDetect(GameObject go)
    {
        detections.Remove(go);
        gate?.PartialUndetect(go);
        OnUndetect?.Invoke(go);
        OnUndetectINSP?.Invoke(go);
        if (stay) stayDetections.Remove(go);
    }
    
    public abstract bool IsDetected(GameObject go);
    
    public void ForceClearAllDetections() => detections.Clear();

    void Start()
    {
        //if(gate == null) Debug.Log("Detector " + name + " has no gate");
    }

    [Serializable]
    public struct TagRequirement
    {
        public bool UseTag;
        [ShowIf("UseTag")] public string tag;
        public bool NotMet(Collider c) => UseTag && !c.CompareTag(tag);
    }
    
}