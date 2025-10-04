using DefaultNamespace.NetworkDirect.Gameplay.Directors;
using DefaultNamespace.NetworkDirect.Gameplay.Entity;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class AllPlayerInfoHandler : NetworkHandler
    {
        [SerializeField] private PlayerPoolDirector playersPool;
        [SerializeField] private long packetCounter;
        [SerializeField] private int lastTickId;
        
        private void Start()
        {
            playersPool = FindFirstObjectByType<PlayerPoolDirector>();
        }
        
        public AllPlayerInfoHandler() : base(IncomingPacketType.AllPlayersInfo)
        {
        }

        public override void OnHandle(IncomingPacketData data)
        {
            if (playersPool == null)
            {
                return;
            }
            IncomingAllPlayersInfoPacket packet = data as IncomingAllPlayersInfoPacket;
            if (packet == null) return;
            if (lastTickId > packet.TickID) return;

            for (int i = 0; i < packet.Count; i++)
            {
                NetPlayerInfo player = packet.Players[i];
                
                Vector3 position = player.position;
                Quaternion rotation = player.rotation;
                Vector3 velocity = player.velocity;
            
                if (float.IsNaN(position.x) || float.IsInfinity(position.x) ||
                    float.IsNaN(position.y) || float.IsInfinity(position.y) ||
                    float.IsNaN(position.z) || float.IsInfinity(position.z))
                {
                    Debug.LogError("Invalid position received: " + position);
                    continue;
                }
            
                if (float.IsNaN(velocity.x) || float.IsInfinity(velocity.x) ||
                    float.IsNaN(velocity.y) || float.IsInfinity(velocity.y) ||
                    float.IsNaN(velocity.z) || float.IsInfinity(velocity.z))
                {
                    Debug.LogError("Invalid velocity received: " + velocity);
                    continue;
                }
            
                if (float.IsNaN(rotation.x) || float.IsInfinity(rotation.x))
                {
                    Debug.LogError("Invalid rotation received: " + rotation);
                    continue;
                }
                
                playersPool.SyncPlayer(player);
            }
            
            lastTickId = packet.TickID;
            packetCounter++;
        }
    }
}