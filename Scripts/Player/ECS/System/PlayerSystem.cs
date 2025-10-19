using CustomUtils;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Extensions;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;

namespace Player.ECS.System
{
    [UpdateInGroup(typeof(FixedStepSimulationSystemGroup), OrderFirst = true)]
    [UpdateBefore(typeof(PhysicsSystemGroup))]
    //[BurstCompile] //in release
    public partial struct PlayerSystem : ISystem
    {
        public void OnCreate(ref SystemState state) { }
        
        //[BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingletonEntity<PlayerInputComponent>(out Entity playerEntity)) return;

            RefRW<PlayerInputComponent> playerInputComponent =
                SystemAPI.GetComponentRW<PlayerInputComponent>(playerEntity);
            
            RefRW<PlayerComponent> playerData =
                SystemAPI.GetComponentRW<PlayerComponent>(playerEntity);
            
            RefRW<PhysicsVelocity> physicsVelocity = SystemAPI.GetComponentRW<PhysicsVelocity>(playerEntity);
            
            RefRW<LocalTransform> localTransform = SystemAPI.GetComponentRW<LocalTransform>(playerEntity);
            
            RefRO<PhysicsMass> physicsMass = SystemAPI.GetComponentRO<PhysicsMass>(playerEntity);
            
            CollisionWorld physicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
            
            
            UpdateMovement(ref playerEntity, ref playerInputComponent.ValueRW, ref playerData.ValueRW, ref physicsVelocity.ValueRW, ref localTransform.ValueRW, SystemAPI.Time.DeltaTime);  
            
            UpdateJump(ref playerEntity, ref physicsWorld, ref playerInputComponent.ValueRW, ref playerData.ValueRW, ref physicsVelocity.ValueRW, physicsMass.ValueRO, ref localTransform.ValueRW, SystemAPI.Time.DeltaTime);

        }

        private void UpdateJump(ref Entity playerEntity, ref CollisionWorld collisionWorld, ref PlayerInputComponent playerInputComponent, ref PlayerComponent playerData
            , ref PhysicsVelocity physicsVelocity, PhysicsMass mass, ref LocalTransform transform,
            float deltaTime)
        {
            if (PhysicsUtils.SphereCast(collisionWorld, 
                    transform.Position, 
                    transform.Position + new float3(0,(playerData.groundCheckDistance) * -1,0),
                    0.3f,
                    out ColliderCastHit hit,
                    playerData.groundFilter))
            {
                playerData.isGrounded = true;
                playerData.groundedTime += deltaTime;
                playerData.notGroundedTime = 0;
            }
            else
            {
                playerData.isGrounded = false;
                playerData.groundedTime = 0;
                playerInputComponent.jumpPressed = false;
                playerData.notGroundedTime += deltaTime;
            }
            
            if (playerData.jumpDelay > 0)
                playerData.jumpDelay -= deltaTime;

            if (playerInputComponent.jumpPressed && playerData.isGrounded && playerData.jumpDelay <= 0)
            {
                physicsVelocity.ApplyLinearImpulse(in mass, new float3(0, 1 * playerData.jumpForce, 0));
                playerData.jumpDelay = 1f;
                playerInputComponent.jumpPressed = false;
            }
        }

        //[BurstCompile]
        private void UpdateMovement(ref Entity playerEntity, ref PlayerInputComponent playerInputComponent, ref PlayerComponent playerData
                                  , ref PhysicsVelocity physicsVelocity, ref LocalTransform transform, float deltaTime)
        {
            float yaw = math.EulerXYZ(playerInputComponent.cameraRotation).y;
            quaternion yawRotation = quaternion.Euler(0f, math.radians(yaw), 0f);

            float3 cameraForward = math.mul(yawRotation, new float3(0, 0, 1));
            float3 cameraRight   = math.mul(yawRotation, new float3(1, 0, 0));
            
            cameraForward.y = 0;
            cameraRight.y = 0;
            
            cameraForward = math.normalize(cameraForward);
            cameraRight = math.normalize(cameraRight);

            float _horizontalInput = playerInputComponent.direction.x;
            float _verticalInput = playerInputComponent.direction.y;

            float3 moveDirection = cameraForward * _verticalInput + cameraRight * _horizontalInput;
            if (math.lengthsq(moveDirection) > 0.0001f)
                moveDirection = math.normalize(moveDirection);
            else
                moveDirection = float3.zero;
            
            float currentSpeed = playerInputComponent.sprintPressed ? playerData.runSpeed : playerData.walkSpeed;

            float3 targetVelocity = moveDirection * currentSpeed;
            targetVelocity.y = physicsVelocity.Linear.y;

            physicsVelocity.Linear = math.lerp(physicsVelocity.Linear, targetVelocity, deltaTime * 10f);

            if (math.lengthsq(moveDirection) > 0.1f)
            {
                quaternion targetRot = quaternion.LookRotationSafe(moveDirection, new float3(0, 1, 0));
                transform.Rotation = math.slerp(transform.Rotation, targetRot, deltaTime * playerData.rotationSpeed);
            }
        }
    }
}