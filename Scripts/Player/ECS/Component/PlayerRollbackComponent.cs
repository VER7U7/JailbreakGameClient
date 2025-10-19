using Unity.Entities;
using Unity.Mathematics;

namespace Player.ECS.Component
{
    public struct PlayerRollbackComponent : IComponentData
    {
        public int activationTick;
        public int currentTick;
        public float3 serverPosition;
        public float3 serverVelocity;
        public quaternion serverRotation;
    }
}