using NetworkDirect.Directors;

namespace NetworkDirect.Handlers
{
    public class DeathHandler : NetworkHandler
    {
        public DeathHandler() : base(IncomingPacketType.ClientDeath)
        {
        }

        public override void OnHandle(IncomingPacketData data)
        {
            IncomingDeathPacket deathPacket = data as IncomingDeathPacket;

            PlayStateDirector.Instance().gameState = GameStateMachine.PlayerDeath;
        }
    }
}