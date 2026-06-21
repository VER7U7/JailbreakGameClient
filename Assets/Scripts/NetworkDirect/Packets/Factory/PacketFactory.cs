using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NetworkDirect
{
    public class PacketFactory : MonoBehaviour
    {

        private static PacketFactory _instance;
        
        private static Dictionary<IncomingPacketType, PacketPool<IncomingPacketData>> _pools;
        public static Dictionary<IncomingPacketType, PacketPool<IncomingPacketData>> Pools
        {
            get
            {
                if (_pools == null)
                {
                    Initialize();
                }
                return _pools;
            }
        }
        
        public static PacketFactory Instance()
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<PacketFactory>();
                //if instance still equals null - game scene not loaded or in critical error
            } 
            return _instance;
        }

        private void Start()
        {
            Initialize();
        }

        private void OnEnable()
        {
            ResetStatics();
            Initialize();
        }
        private static void ResetStatics()
        {
            _pools = null;
            Debug.Log("Reset Statics");
        }
        
        private static void Initialize()
        {
            if (_pools != null) return;
            
            _pools = new Dictionary<IncomingPacketType, PacketPool<IncomingPacketData>>();
            
            Assembly assembly = Assembly.GetExecutingAssembly();
            var packetTypes = assembly.GetTypes().Where(t => t.IsClass &&
                                                             !t.IsAbstract &&
                                                             t.IsSubclassOf(typeof(IncomingPacketData)) &&
                                                             t.Namespace == "NetworkDirect");
            foreach (Type packetType in packetTypes)
            {
                try
                {
                    var instance = Activator.CreateInstance(packetType) as IncomingPacketData;
                    if (instance != null && !_pools.ContainsKey(instance.Type))
                    {
                        _pools[instance.Type] = new PacketPool<IncomingPacketData>(packetType, 1024);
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
            if (Pools.TryGetValue(type, out var pool))
            {
                var packet = pool.Get();
                if (packet != null)
                {
                    return packet.Deserialize(payloadData);
                }
            }
            return null;
        }

        public static void Release(IncomingPacketData packet)
        {
            if (Pools.TryGetValue(packet.Type, out var pool))
            {
                pool.Release(packet);   
            }
            else
            {
                Debug.LogWarning($"[PacketFactory] No pool found for type {packet.Type}");
            }
        }
    }

    public class PacketPool<T> where T : IncomingPacketData
    {
        private readonly ConcurrentQueue<T> freeObjects = new ConcurrentQueue<T>();
        private readonly List<T> allObjects = new List<T>();
        private readonly int maxSize;
        private readonly Type objectType;

        public PacketPool(Type type, int maxSize)
        {
            this.maxSize = maxSize;
            objectType = type;
        }

        public T Get()
        {
            if (freeObjects.TryDequeue(out var obj))
            {
                obj.ToDispose = false;
                return obj;
            }

            lock (allObjects)
            {
                if (allObjects.Count < maxSize)
                {
                    var newObj = Activator.CreateInstance(objectType) as T;
                    allObjects.Add(newObj);
                    Debug.Log($"[PacketPool] Created new {objectType.Name}, Total={allObjects.Count}");
                    return newObj;
                }
            }
            
            Debug.LogWarning($"[PacketPool] Limit reached for {objectType.Name}");
            return null;
        }

        public void Release(T obj)
        {
            if (obj == null) return;
            obj.ToDispose = true;
            freeObjects.Enqueue(obj);
            
        }
    }

}