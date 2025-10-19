using Unity.Entities;
using Unity.Physics;

public struct PlayerComponent : IComponentData
{
    public float walkSpeed;
    public float runSpeed;
    public float rotationSpeed;
    public float jumpForce;
    public float groundCheckDistance;

    public float jumpDelay;
    
    public bool isGrounded;
    public CollisionFilter groundFilter;
    public float groundedTime;
    public float notGroundedTime;
}
