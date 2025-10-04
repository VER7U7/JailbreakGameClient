using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NetworkDirect.Handlers;
using UnityEngine;

namespace NetworkDirect
{
    public class NetworkHandlersRegistry : MonoBehaviour
    {
        [SerializeField] private IncomingPacketType[] whiteList;
        private static NetworkHandlersRegistry _instance;
        private Dictionary<IncomingPacketType, Action<IncomingPacketData>> packetHandlers;
        public Dictionary<IncomingPacketType, Action<IncomingPacketData>> PacketHandlers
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
        
        public static NetworkHandlersRegistry Instance()
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<NetworkHandlersRegistry>();
                //if instance still equals null - game scene not loaded or in critical error
            } 
            return _instance;
        }

        private void Start()
        {
            OnLoad();
        }

        private void OnEnable()
        {
            ResetStatics();
            OnLoad();
        }

        public Action<IncomingPacketData> GetRegisteredPacketHandler(IncomingPacketType packetHandlerType)
        {
            PacketHandlers.TryGetValue(packetHandlerType, out Action<IncomingPacketData> handler);
            return handler;
        }
        
        private void ResetStatics()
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
        
        private void OnLoad()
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
                 
                    bool entersToWhile = false;
                    foreach (IncomingPacketType whiteType in whiteList)
                    {
                        if (whiteType == handlerPrototype.Type) entersToWhile = true;
                    }

                    if (entersToWhile)
                        packetHandlers.Add(handlerPrototype.Type, (handlerPrototype).OnHandle);
                    else
                        handlerPrototype.enabled = false;
                }
                catch (Exception e)
                {
                    Debug.LogError(e.Message);
                }
            }
        }
    }
}