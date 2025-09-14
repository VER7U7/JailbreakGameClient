

using NetworkDirect.Directors;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class DisconnectHandler : NetworkHandler
    {
        private ConnectionManager _manager;
        
        public DisconnectHandler() : base(IncomingPacketType.DisconnectPacket) {}

        public void Start()
        {
            _manager = transform.parent.GetComponent<ConnectionManager>();
        }

        public override void OnHandle(IncomingPacketData data)
        {   
            IncomingDisconnectPacket disconnectPacket = data as IncomingDisconnectPacket;
            Debug.Log("Disconnected from the server by reason: " + disconnectPacket.Reason);
            PlayStateDirector.Instance().disconnectReason = disconnectPacket.Reason;
            PlayStateDirector.Instance().gameState = GameStateMachine.Disconnected;
            _manager.CloseConnection();
        }
    }
}