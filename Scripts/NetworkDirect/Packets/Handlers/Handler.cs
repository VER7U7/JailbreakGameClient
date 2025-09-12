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

        [RuntimeInitializeOnLoadMethod]
        public static void OnLoad()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            var handlers = assembly.GetTypes().Where(t => t.IsClass &&
                                                             !t.IsAbstract &&
                                                             t.IsSubclassOf(typeof(NetworkHandler)) &&
                                                             t.Namespace == "NetworkDirect.Handlers");
            
            foreach (Type handlerType in handlers)
            {
                try
                {
                    NetworkHandler handlerPrototype = Activator.CreateInstance(handlerType) as NetworkHandler;
                    GameObject handlerListener = GameObject.Find("HandlerListener");
                    if (handlerListener.GetComponent(handlerType) == null)
                    {
                        handlerListener.AddComponent(handlerType);
                    }
                    NetworkDispatcher.RegisterPacketHandler(handlerPrototype.Type, (handlerListener.GetComponent(handlerType) as NetworkHandler).OnHandle);

                }
                catch (Exception e)
                {
                    Debug.LogError(e.Message);
                }
            }
        }
    }
}