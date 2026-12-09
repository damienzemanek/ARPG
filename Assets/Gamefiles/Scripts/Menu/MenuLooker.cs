using UnityEngine;

public class MenuLooker : MonoBehaviour
{
    public Vector2 mouseDelta;
    public float sensitivity = 0.1f;
    public float smoothTime = 0.1f;
    public float maxAddedRotValue = 10f;
    public Transform cam;

    public Vector2 startRot;
    Vector2 targetRot;
    Vector2 vel;

    void Start()
    {
        Vector3 rot = cam.localEulerAngles;
        startRot = new Vector2(
            Mathf.DeltaAngle(0, rot.x),
            Mathf.DeltaAngle(0, rot.y)
        );
        targetRot = startRot;
    }

    void Update()
    {
        mouseDelta = Input.mousePositionDelta;

        targetRot.x -= mouseDelta.y * sensitivity;
        targetRot.y += mouseDelta.x * sensitivity;

        targetRot.x = Mathf.Clamp(
            targetRot.x,
            startRot.x - maxAddedRotValue,
            startRot.x + maxAddedRotValue
        );
        
        targetRot.y = Mathf.Clamp(
            targetRot.y,
            startRot.y - maxAddedRotValue,
            startRot.y + maxAddedRotValue
        );

        float x = Mathf.SmoothDampAngle(
            Mathf.DeltaAngle(0, cam.localEulerAngles.x),
            targetRot.x,
            ref vel.x,
            smoothTime
        );

        float y = Mathf.SmoothDampAngle(
            Mathf.DeltaAngle(0, cam.localEulerAngles.y),
            targetRot.y,
            ref vel.y,
            smoothTime
        );

        cam.localRotation = Quaternion.Euler(x, y, 0);
    }
}