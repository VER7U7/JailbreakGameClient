using DefaultNamespace.NetworkDirect.Gameplay.Directors;
using DefaultNamespace.NetworkDirect.Gameplay.Entity;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class AddPlayerHandler : NetworkHandler
    {
        [SerializeField] private PlayerPoolDirector playersPool;
        [SerializeField] private long packetCounter;

        private void Start()
        {
            playersPool = FindFirstObjectByType<PlayerPoolDirector>();
        }
        
        public AddPlayerHandler() : base(IncomingPacketType.AddPlayer)
        {
        }

        public override void OnHandle(IncomingPacketData data)
        {
            IncomingAddPlayerPacket packet = data as IncomingAddPlayerPacket;
            if (packet == null)
                return;
            
            for (int i = 0; i < packet.Count; i++)
            {
                NetPlayerInfo player = packet.Players[i];
                playersPool.AddPlayer(player);
            }

            packetCounter++;
        }
    }
}