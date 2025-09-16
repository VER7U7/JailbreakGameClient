using System;
using System.Collections;
using UnityEngine;
using CustomUtils;

namespace NetworkDirect.Handlers
{
    public class PingHandler : NetworkHandler
    {
        private ConnectionManager _connectionManager;
        private NetworkEngine _networkEngine;

        private long sendedTime = 0;

        public PingHandler() : base(IncomingPacketType.PingPacket) {}
        
        void Start()
        {
            _connectionManager = transform.parent.GetComponent<ConnectionManager>();
            _networkEngine = transform.parent.GetComponent<NetworkEngine>();
        }

        void Update()
        {
            if (sendedTime < DateTimeOffset.Now.ToUnixTimeMilliseconds() - 1024)
            {
                sendedTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                StartCoroutine(AskUpdateCoroutine());
            }
        }

        IEnumerator AskUpdateCoroutine()
        {
            yield return new WaitForSeconds(1f);
            if (_connectionManager.currentConnectionState == ConnectionState.Connected)
            {
                _networkEngine._pingSentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                _connectionManager.SendOutgoingPacket(new OutgoingPingPacket(0, DateTimeOffset.Now.ToUnixTimeMilliseconds()));
            }
        }
        
        public override void OnHandle(IncomingPacketData data)
        {
        }
    }
}