// Made by SpriteRig. The character stands idle and walks left and right.
// Everything else (jumping, attacks, enemies) is yours to add.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Tooltip("Walking speed, in units per second. It starts matched to this character's size.")]
    public float speed = 2.2f;

    [Tooltip("The character's picture: the child object named Sprite.")]
    public SpriteRenderer sprite;

    [Tooltip("Plays the character's animations (idle and walk), from its SpriteRig export.")]
    public Animator animator;

    [Tooltip("The camera, which follows the character.")]
    public Transform view;

    [Tooltip("How far above the character's feet the camera looks.")]
    public float viewHeight = 1.15f;

    [Tooltip("The way the character is drawn: 1 facing right, -1 facing left, 0 facing the camera (then it is never mirrored).")]
    public int drawnFacing = 1;

    [Tooltip("Untick to move the character from your own code with Walk(), for example from buttons on a touch screen.")]
    public bool readKeyboard = true;

    Rigidbody2D body;
    float direction;
    string playing = "";

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    // Walk left (-1), walk right (1) or stand still (0).
    public void Walk(float newDirection)
    {
        direction = Mathf.Clamp(newDirection, -1f, 1f);
    }

    void Update()
    {
        if (readKeyboard) Walk(KeyboardDirection());

        if (direction != 0f)
        {
            // A side view is drawn facing one way: mirror it to walk the other way.
            if (drawnFacing != 0) sprite.flipX = (direction > 0f) != (drawnFacing > 0);
            Play("walk");
        }
        else
        {
            Play("idle");
        }
    }

    void FixedUpdate()
    {
        // Sideways from the keys; falling is left to gravity, which keeps the
        // character on the floor.
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = new Vector2(direction * speed, body.linearVelocity.y);
#else
        body.velocity = new Vector2(direction * speed, body.velocity.y);
#endif
    }

    void LateUpdate()
    {
        if (view != null) view.position = new Vector3(transform.position.x, transform.position.y + viewHeight, view.position.z);
    }

    // Starts an animation by name, unless it is the one already playing.
    void Play(string clip)
    {
        if (playing == clip) return;
        playing = clip;
        animator.Play(clip);
    }

    static float KeyboardDirection()
    {
        float direction = 0f;
#if ENABLE_INPUT_SYSTEM
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) direction -= 1f;
            if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) direction += 1f;
        }
#else
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) direction -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) direction += 1f;
#endif
        return direction;
    }

    void OnGUI()
    {
        GUI.Label(new Rect(24f, 16f, 700f, 32f), "Left and Right arrow keys (or A and D) to walk");
    }
}
