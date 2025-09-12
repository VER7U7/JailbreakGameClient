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

        private bool sended = false;

        public PingHandler() : base(IncomingPacketType.PingPacket) {}
        
        void Start()
        {
            _connectionManager = transform.parent.GetComponent<ConnectionManager>();
            _networkEngine = transform.parent.GetComponent<NetworkEngine>();
        }

        void Update()
        {
            if (!sended)
            {
                sended = true;
                StartCoroutine(AskUpdateCoroutine());
            }
        }

        IEnumerator AskUpdateCoroutine()
        {
            yield return new WaitForSeconds(1f);
            sended = false;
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