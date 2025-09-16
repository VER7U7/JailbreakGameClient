using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NetworkDirect
{
    public class PacketFactory
    {

        public static Dictionary<IncomingPacketType, List<IncomingPacketData>> _packetPrototypes;

        public static Dictionary<IncomingPacketType, List<IncomingPacketData>> PacketPrototypes
        {
            get
            {
                if (_packetPrototypes == null)
                {
                    Initialize();
                }
                return _packetPrototypes;
            }
        }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _packetPrototypes = null;
            Debug.Log("Reset Statics");
        }
        
        [RuntimeInitializeOnLoadMethod]
        public static void Initialize()
        {
            if (_packetPrototypes != null) return;
            
            _packetPrototypes = new Dictionary<IncomingPacketType, List<IncomingPacketData>>();
            
            Assembly assembly = Assembly.GetExecutingAssembly();
            var packetTypes = assembly.GetTypes().Where(t => t.IsClass &&
                                                             !t.IsAbstract &&
                                                             t.IsSubclassOf(typeof(IncomingPacketData)) &&
                                                             t.Namespace == "NetworkDirect");
            foreach (Type packetType in packetTypes)
            {
                try
                {
                    IncomingPacketData packetInstance = Activator.CreateInstance(packetType) as IncomingPacketData;
                    if (!_packetPrototypes.ContainsKey(packetInstance.Type))
                    {
                        List<IncomingPacketData> packetDataList = new List<IncomingPacketData>();
                        _packetPrototypes.Add(packetInstance.Type, packetDataList);
                        packetDataList.Add(packetInstance);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError(e.Message);
                }
            }
        }

        public static IncomingPacketData GetDeserializedPacket(IncomingPacketType type, byte[] payloadData)
        {
            if (PacketPrototypes.TryGetValue(type, out List<IncomingPacketData> prototypeList))
            {
                IncomingPacketData lastData = null;
                foreach (IncomingPacketData prototype in prototypeList)
                {
                    if (prototype.ToDispose)
                    {
                        prototype.ToDispose = false;
                        return prototype.Deserialize(payloadData);
                    }
                    lastData = prototype;
                }

                if (lastData != null)
                {
                    IncomingPacketData prototype = Activator.CreateInstance(lastData.GetType()) as IncomingPacketData;
                    if (prototype == null)
                        return null;
                    prototype.ToDispose = false;
                    prototypeList.Add(prototype);
                    return prototype.Deserialize(payloadData);
                }
            }
            return null;
        }
        
        
    }
}