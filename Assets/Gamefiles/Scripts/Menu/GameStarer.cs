using EMILtools.Extensions;
using UnityEngine;
using UnityEngine.Events;

public class GameStarer : MonoBehaviour
{
    public float timeUntilAbleToStart = 8f;
    public float timerToStart = 0;

    public Animator menuAnimator;
    public string startGameName = "StartGame";

    public bool hitStart = false;
    public UnityEvent onGameStart;
    
    void Start()
    {
        hitStart = false;
        timerToStart = 0;
    }
    
    void Update()
    {
        if(hitStart) return;
        if(timerToStart < timeUntilAbleToStart) timerToStart += Time.deltaTime;
        else
        {
            if (!Input.anyKey) return;
            hitStart = true;
            menuAnimator.CrossFadeOnEnd(startGameName, 0.2f, () => onGameStart?.Invoke());
        }
    }
    
    
}
