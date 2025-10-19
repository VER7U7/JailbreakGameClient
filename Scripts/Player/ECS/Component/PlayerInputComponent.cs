using Unity.Entities;
using Unity.Mathematics;


public struct PlayerInputComponent : IComponentData
{
    public float3 cameraPosition;
    public quaternion cameraRotation;
    
    public float2 direction;
    public bool jumpPressed;
    public bool sprintPressed;
}
