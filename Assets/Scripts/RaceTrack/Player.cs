using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    [SerializeField] float maxSpeed = 3f;         
    [SerializeField] float maxReverseSpeed = 1f;  
    [SerializeField] float acceleration = 4f;     
    [SerializeField] float turnRadius = 0.5f;   
    [SerializeField, Range(0f, 1f)] float grip = 0.4f; 

    Rigidbody2D rb;
    InputAction moveAction;
    Vector2 move;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        moveAction = InputSystem.actions.FindAction("Player/Move");
    }

    void Update()
    {
        move = moveAction.ReadValue<Vector2>();

        float largest = Mathf.Max(Mathf.Abs(move.x), Mathf.Abs(move.y));
        if (largest > 0f)
            move *= move.magnitude / largest;
    }

    void FixedUpdate()
    {
        Drive(move.y, move.x);
    }
    
    public void Drive(float throttle, float steer)
    {
        Vector2 forward = rb.GetRelativeVector(Vector2.right);
        Vector2 side = rb.GetRelativeVector(Vector2.up);

        float forwardSpeed = Vector2.Dot(rb.linearVelocity, forward);
        float sideSpeed = Vector2.Dot(rb.linearVelocity, side);

        float targetSpeed = throttle * (throttle >= 0f ? maxSpeed : maxReverseSpeed);
        forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);
        sideSpeed *= 1f - grip;

        rb.linearVelocity = forward * forwardSpeed + side * sideSpeed;

        // Turning depends on speed, so the car can't spin in place and steers correctly in reverse.
        rb.angularVelocity = -steer * forwardSpeed / turnRadius * Mathf.Rad2Deg;
    }
}
