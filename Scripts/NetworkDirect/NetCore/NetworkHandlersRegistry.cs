using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NetworkDirect.Handlers;
using UnityEngine;

namespace NetworkDirect
{
    public class NetworkHandlersRegistry
    {
        private static Dictionary<IncomingPacketType, Action<IncomingPacketData>> packetHandlers;

        /*
         * CALL ONLY FROM UNITY MAIN THREAD!
         *
         * 
         */
        public static Dictionary<IncomingPacketType, Action<IncomingPacketData>> PacketHandlers
        {
            get
            {
                if (packetHandlers == null)
                {
                    OnLoad();
                }
                return packetHandlers;
            }  
        }
        
        public static Action<IncomingPacketData> GetRegisteredPacketHandler(IncomingPacketType packetHandlerType)
        {
            PacketHandlers.TryGetValue(packetHandlerType, out Action<IncomingPacketData> handler);
            return handler;
        }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            packetHandlers = null;

            GameObject handlerListener = GameObject.Find("HandlerListener");
            if (handlerListener != null)
            {
                var oldHandlers = handlerListener.GetComponents<NetworkHandler>();
                foreach (var h in oldHandlers)
                {
                    GameObject.DestroyImmediate(h);
                }
            }
        }
        
        [RuntimeInitializeOnLoadMethod]
        public static void OnLoad()
        {
            packetHandlers = new Dictionary<IncomingPacketType, Action<IncomingPacketData>>();
            
            Assembly assembly = Assembly.GetExecutingAssembly();
            var handlers = assembly.GetTypes().Where(t => t.IsClass &&
                                                          !t.IsAbstract &&
                                                          t.IsSubclassOf(typeof(NetworkHandler)) &&
                                                          t.Namespace == "NetworkDirect.Handlers");
            
            foreach (Type handlerType in handlers)
            {
                try
                {
                    NetworkHandler handlerPrototype = null;
                    GameObject handlerListener = GameObject.Find("HandlerListener");
                    if ((handlerPrototype = handlerListener.GetComponent(handlerType) as NetworkHandler) == null)
                    {
                        handlerPrototype = handlerListener.AddComponent(handlerType) as NetworkHandler;
                    }

                    if (handlerPrototype == null) return;
                    
                    packetHandlers.Add(handlerPrototype.Type, (handlerPrototype).OnHandle);
                }
                catch (Exception e)
                {
                    Debug.LogError(e.Message);
                }
            }
        }
    }
}