using System;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;

public class InteractorUi : MonoBehaviour
{
    [Serializable]
    public struct AvailableInteractable
    {
        public Interactable interactableTarget;
        public InteractFollowerUI follower;
    }

    [SerializeField] public List<AvailableInteractable> availableInteractables = new();
    [SerializeField] Vector3 offset = Vector3.up * 2f;
    [SerializeField] float closeDistance = 3f;
    [Required] [SerializeField] GameObject followerPrefab;
    [Required] [SerializeField] Transform followerParent;
    [Required] [SerializeField] Camera cam;

    void LateUpdate()
    {
        for (int i = availableInteractables.Count - 1; i >= 0; i--)
        {
            var avaliable = availableInteractables[i];

            // Target destroyed
            if (avaliable.interactableTarget == null)
            {
                if (avaliable.follower == null) return;
                Destroy(avaliable.follower.gameObject);
                availableInteractables.RemoveAt(i);
                continue;
            }

            if (!avaliable.interactableTarget.gameObject.activeInHierarchy)
            {
                if (avaliable.follower == null) return;
                Destroy(avaliable.follower.gameObject);
                availableInteractables.RemoveAt(i);
                continue;
            }

            // Follower destroyed unexpectedly
            if (avaliable.follower == null)
            {
                availableInteractables.RemoveAt(i);
                continue;
            }

            Vector3 screenPos = cam.WorldToScreenPoint(
                avaliable.interactableTarget.transform.position + offset);

            bool visible = screenPos.z >= 0f;

            if (avaliable.follower.gameObject.activeSelf != visible) avaliable.follower.gameObject.SetActive(visible);
            if (visible)
            {
                avaliable.follower.transform.position = screenPos;
                // if(avaliable.interactableTarget.isBeingLookedAt)
                // {
                //     avaliable.follower.IsBeingLookedAt();
                //     avaliable.interactableTarget.canInteract = true;
                // }
                // else
                // {
                //     avaliable.interactableTarget.canInteract = false;
                //     avaliable.follower.IsNotBeingLookedAt();
                // }
            }
            
        }
        
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.gameObject.Has<Interactable>(out _)) return;
        if (availableInteractables.Any(x => x.interactableTarget == other.gameObject)) return;

        var interactable = new AvailableInteractable
        {
            interactableTarget = other.gameObject.Get<Interactable>(),
            follower = Instantiate(followerPrefab, followerParent).Get<InteractFollowerUI>()
        };

        availableInteractables.Add(interactable);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.gameObject.Has<Interactable>(out _)) return;

        int index = availableInteractables.FindIndex( 
            x => x.interactableTarget.gameObject == other.gameObject);
        if (index < 0) return;
        if (availableInteractables[index].follower != null) Destroy(availableInteractables[index].follower.gameObject);
        availableInteractables.RemoveAt(index);
    }

    void OnDisable()
    {
        for (int i = 0; i < availableInteractables.Count; i++)
        {
            if (availableInteractables[i].follower != null)
                Destroy(availableInteractables[i].follower);
        }

        availableInteractables.Clear();
    }
}