using System.Collections.Generic;
using NetworkDirect.Handlers;
using Player.ECS.Component;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using NotImplementedException = System.NotImplementedException;

namespace Player.ECS.System
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class PlayerRollbackSystem : SystemBase
    {
        private World rollbackWorld;
        public NativeArray<FootInputState> inputHistory;
        public NativeArray<FootPlayerState> playerHistory;
        public NativeReference<bool> IsSyncReady;

        private EntityManager entityManager;
        public float viewRadius = 50f;

        protected override void OnCreate()
        {
            base.OnCreate();

            inputHistory = new NativeArray<FootInputState>(1024, Allocator.Persistent);
            playerHistory = new NativeArray<FootPlayerState>(1024, Allocator.Persistent);
            IsSyncReady = new NativeReference<bool>(true, Allocator.Persistent);
            entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        }

        protected override void OnDestroy()
        {
            inputHistory.Dispose();
            playerHistory.Dispose();
            IsSyncReady.Dispose();

            rollbackWorld?.Dispose();
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
            if (!SystemAPI.TryGetSingletonEntity<PlayerRollbackComponent>(out Entity player))
                return;

            PlayerRollbackComponent rollbackComponent =
                SystemAPI.GetComponentRO<PlayerRollbackComponent>(player).ValueRO;

            

            PlayerInputComponent currentInputBackup = SystemAPI.GetComponentRO<PlayerInputComponent>(player).ValueRO;
            
            if (rollbackWorld == null)
            {
                rollbackWorld = new World("RollbackWorld", WorldFlags.Simulation);
                var systems = DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default);
                DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(rollbackWorld, systems);
            }
            
            /*NativeList<Entity> entitiesToCopy = new NativeList<Entity>();
            EntityQuery allEntityQuery = entityManager.CreateEntityQuery(typeof(LocalTransform), typeof(PhysicsCollider));
            NativeArray<Entity> allEntity = allEntityQuery.ToEntityArray(Allocator.Temp);

            foreach (Entity e in allEntity)
            {
                LocalTransform localTransform = entityManager.GetComponentData<LocalTransform>(e);
                
                float3 playerPos = rollbackComponent.serverPosition;
                if (math.distance(localTransform.Position, playerPos) <= viewRadius || e == player)
                    entitiesToCopy.Add(e);
            }*/
            
            
            rollbackWorld.EntityManager.DestroyAndResetAllEntities();
            rollbackWorld.EntityManager.CopyAndReplaceEntitiesFrom(World.EntityManager);

            EntityQuery playerFindQuery = rollbackWorld.EntityManager.CreateEntityQuery(typeof(PlayerInputComponent), typeof(PlayerComponent));
            Entity rollbackPlayer = playerFindQuery.GetSingletonEntity();
            
            rollbackWorld.EntityManager.RemoveComponent<PlayerRollbackComponent>(player);
            rollbackWorld.EntityManager.SetComponentData(rollbackPlayer, new LocalTransform()
            {
                Position = rollbackComponent.serverPosition,
                Rotation = rollbackComponent.serverRotation
            });
            rollbackWorld.EntityManager.SetComponentData(rollbackPlayer, new PhysicsVelocity()
            {
                Linear = rollbackComponent.serverVelocity,
            });
            
            float fixedTimestep = 1f / 64f;
            
            int activationTick = rollbackComponent.activationTick;
            int currentTick = rollbackComponent.currentTick;
            /*while (activationTick <= currentTick)
            {
                PlayerInputComponent currentInputComponent = rollbackWorld.EntityManager.GetComponentData<PlayerInputComponent>(rollbackPlayer);

                FootInputState inputState = inputHistory[(activationTick) % inputHistory.Length];

                currentInputComponent.cameraPosition = inputState.cameraPosition;
                currentInputComponent.cameraRotation = inputState.cameraRotation;
                currentInputComponent.direction =
                    new float2(inputState.horizontalAxis, inputState.verticalAxis);
                currentInputComponent.jumpPressed = inputState.jumpButtonDown;
                currentInputComponent.sprintPressed = inputState.sprintButtonDown;

                rollbackWorld.Update();
                
                playerFindQuery = rollbackWorld.EntityManager.CreateEntityQuery(typeof(PlayerInputComponent), typeof(PlayerComponent));
                rollbackPlayer = playerFindQuery.GetSingletonEntity();

                LocalTransform localTransform = SystemAPI.GetComponentRO<LocalTransform>(rollbackPlayer).ValueRO;

                FootPlayerState playerState = playerHistory[(activationTick) % playerHistory.Length];
                playerState.position = localTransform.Position;
                playerState.rotation = localTransform.Rotation;
                playerHistory[(activationTick) % playerHistory.Length] = playerState;

                activationTick++;
            }*/
            
            /*var finalState = playerHistory[currentTick % playerHistory.Length];
            SystemAPI.SetComponent(player, new LocalTransform
            {
                Position = finalState.position,
                Rotation = finalState.rotation
            });*/
            Debug.Log("Set position to");

            EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
            manager.RemoveComponent<PlayerRollbackComponent>(player);

            IsSyncReady.Value = true;
        }
    }
}