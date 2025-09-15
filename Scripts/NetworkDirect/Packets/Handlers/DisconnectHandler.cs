

using System.Collections;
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
            if (PlayStateDirector.Instance().gameState != GameStateMachine.Disconnected)
            {
                IncomingDisconnectPacket disconnectPacket = data as IncomingDisconnectPacket;
                Debug.Log("Disconnected from the server by reason: " + disconnectPacket.Reason);
                PlayStateDirector.Instance().disconnectReason = disconnectPacket.Reason;
                PlayStateDirector.Instance().gameState = GameStateMachine.Disconnected;
                StartCoroutine(WaitForDisconnect());
            }
        }

        IEnumerator WaitForDisconnect()
        {
            yield return new WaitForSeconds(1f);
            _manager.CloseConnection();
        }
    }
}