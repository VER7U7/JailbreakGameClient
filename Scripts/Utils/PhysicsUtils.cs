using Unity.Mathematics;
using Unity.Physics;

namespace CustomUtils
{
    public class PhysicsUtils
    {
        public static bool SphereCast(
            CollisionWorld collisionWorld,
            float3 start,
            float3 end,
            float radius,
            out ColliderCastHit hit,
            CollisionFilter filter = default)
        {
            var sphereCollider = SphereCollider.Create(
                new SphereGeometry
                {
                    Center = float3.zero,
                    Radius = radius
                },
                filter.Equals(default) ? CollisionFilter.Default : filter
            );

            bool hasHit;
            unsafe
            {
                var input = new ColliderCastInput
                {
                    Collider = (Collider*)sphereCollider.GetUnsafePtr(),
                    Orientation = quaternion.identity,
                    Start = start,
                    End = end
                };

                hasHit = collisionWorld.CastCollider(input, out hit);
            }

            sphereCollider.Dispose();
            return hasHit;
        }

    }
}