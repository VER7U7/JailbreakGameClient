using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

namespace NetworkDirect
{
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static readonly ConcurrentQueue<Action> _executionQueue = new ConcurrentQueue<Action>();

        private static UnityMainThreadDispatcher _instance;
        public static UnityMainThreadDispatcher Instance()
        {
            if (_instance == null)
            {
                // Используем FindFirstObjectByType вместо устаревшего FindObjectOfType
                _instance = FindFirstObjectByType<UnityMainThreadDispatcher>();
                if (_instance == null)
                {
                    GameObject obj = new GameObject("UnityMainThreadDispatcher");
                    _instance = obj.AddComponent<UnityMainThreadDispatcher>();
                    DontDestroyOnLoad(obj); // Сохранить объект между сценами
                }
            }
            return _instance;
        }

        public void Enqueue(Action action)
        {
            _executionQueue.Enqueue(action);
        }

        void Update()
        {
            int maxPerFrame = 100;
            int processed = 0;
            
            while (processed < maxPerFrame && _executionQueue.TryDequeue(out var action))
            {
                action?.Invoke();
                processed++;
            }
        }
    }
}