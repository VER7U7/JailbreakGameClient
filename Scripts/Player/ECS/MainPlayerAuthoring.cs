using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Authoring;
using UnityEngine;

class MainPlayerAuthoring : MonoBehaviour
{
    public float walkSpeed;
    public float runSpeed;
    public float rotationSpeed;
    public float jumpForce;
    public float groundCheckDistance;

    [Header("Collision Filter")] 
    public PhysicsCategoryTags dontJumpOn;
}

class MainPlayerAuthoringBaker : Baker<MainPlayerAuthoring>
{
    public override void Bake(MainPlayerAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.Dynamic);
        
        AddComponent(entity, new PlayerInputComponent()
        {
            direction = new float2(0, 0),
            jumpPressed = false,
            sprintPressed = false
        });

        var filter = new CollisionFilter()
        {
            BelongsTo = authoring.dontJumpOn.Value,
            CollidesWith = ~authoring.dontJumpOn.Value,
            GroupIndex = 0
        };

        AddComponent(entity, new PlayerComponent()
        {
            walkSpeed = authoring.walkSpeed,
            runSpeed = authoring.runSpeed,
            rotationSpeed = authoring.rotationSpeed,
            jumpForce = authoring.jumpForce,
            groundFilter = filter,
            groundCheckDistance = authoring.groundCheckDistance,
            isGrounded = false,
            groundedTime = 0,
        });
    }
}
