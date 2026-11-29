using System;
using System.Collections;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(ItemDistributor))]
public class BattlemodeEndStateManagement : MonoBehaviour
{
    public enum EndStates
    {
        Win,
        Lose,
    }

    [Required] public ItemDistributor itemDistributor;
    [Required] public GameObject continueButton;
    
    [Required] public GameObject dispWin;
    [Required] public Animator winAnimator;
    public string winStartAnimationName;
    
    [Required] public GameObject dispLose;
    [Required] public Animator loseAnimator;
    public string loseStartAnimationName;
    

    void Awake()
    {
        continueButton.gameObject.SetActive(false);
        dispLose.SetActive(false);
        dispWin.SetActive(false);
    }

    [Button]
    public void EndStateWith(EndStates endState)
    {
        switch (endState)
        {
            case EndStates.Win: Win(); break;
            case EndStates.Lose: Lose(); break;
        }
    }

    void Win()
    {
        dispWin.SetActive(true);
        SessionData.Instance.currentPlayerEvent = PlayerEvents.PlayerEvent.MostRecentPosition;
        winAnimator.PlayOnEnd(winStartAnimationName, () =>
        {
            itemDistributor.Distrubute(SessionData.Instance.currentBattlemodePotentialRewards, () => continueButton.gameObject.SetActive(true));
        });
    }

    void Lose()
    {
        dispLose.SetActive(true);
        SessionData.Instance.currentPlayerEvent = PlayerEvents.PlayerEvent.Respawn;
        loseAnimator.PlayOnEnd(loseStartAnimationName, () => continueButton.gameObject.SetActive(true));
    }
}
