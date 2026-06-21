using DefaultNamespace.NetworkDirect.Gameplay.Directors;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class DeletePlayerHandler : NetworkHandler
    {
        [SerializeField] private PlayerPoolDirector playersPool;
        [SerializeField] private long packetCounter;


        private void Start()
        {
            playersPool = FindFirstObjectByType<PlayerPoolDirector>();
        }
        
        public DeletePlayerHandler() : base(IncomingPacketType.DeletePlayer)
        {
        }

        public override void OnHandle(IncomingPacketData data)
        {
            IncomingDeletePlayerPacket packet = data as IncomingDeletePlayerPacket;
            if (packet == null) return;

            for (int i = 0; i < packet.Count; i++)
            {
                playersPool.DeletePlayer(packet.DeletePlayers[i]);
            }
            
            packetCounter++;
        }
    }
}