using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public abstract class NetworkHandler : MonoBehaviour
    {
        public IncomingPacketType Type { get; private set; }

        public abstract void OnHandle(IncomingPacketData data);

        public NetworkHandler(IncomingPacketType type) => Type = type;
        
    }
}