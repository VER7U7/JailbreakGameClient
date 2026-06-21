using NetworkDirect.Directors;

namespace NetworkDirect.Handlers
{
    public class SpectatorHandler : NetworkHandler
    {
        private ConnectionManager _connectionManager;
        
        public SpectatorHandler() : base(IncomingPacketType.ClientSpectator) {}

        public void Start()
        {
            _connectionManager = transform.parent.GetComponent<ConnectionManager>();
        }
        

        public override void OnHandle(IncomingPacketData data)
        {
            PlayStateDirector.Instance().gameState = GameStateMachine.Spectator;
            
            //todo: implement spectator animation
        }
    }
}