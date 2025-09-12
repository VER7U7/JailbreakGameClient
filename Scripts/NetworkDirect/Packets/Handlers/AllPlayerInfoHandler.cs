using DefaultNamespace.NetworkDirect.Gameplay.Directors;
using DefaultNamespace.NetworkDirect.Gameplay.Entity;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class AllPlayerInfoHandler : NetworkHandler
    {
        [SerializeField] private PlayerPoolDirector playersPool;
        [SerializeField] private long packetCounter;
        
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

            for (int i = 0; i < packet.Count; i++)
            {
                NetPlayerInfo player = packet.Players[i];
                    playersPool.SyncPlayer(player);
            }
            
            packetCounter++;
        }
    }
}