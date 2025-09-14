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
            IncomingAllPlayersInfoPacket packet = data as IncomingAllPlayersInfoPacket;
            if (packet == null) return;
            if (lastTickId > packet.TickID) return;

            for (int i = 0; i < packet.Count; i++)
            {
                NetPlayerInfo player = packet.Players[i];
                    playersPool.SyncPlayer(player);
            }
            
            lastTickId = packet.TickID;
            packetCounter++;
        }
    }
}