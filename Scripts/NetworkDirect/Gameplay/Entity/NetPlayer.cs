using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Diagnostics;
using CustomUtils;
using Utils = CustomUtils.Utils;

namespace DefaultNamespace.NetworkDirect.Gameplay.Entity
{
    public class NetPlayer : MonoBehaviour
    {
        [Header("Runtime")] 
        public Rigidbody rb;
        public NetworkEngine netEngine;

        [Header("Interpolation settings")] 
        [SerializeField] private float interpDelay = 0.1f;
        [SerializeField] private int maxBufferSize = 10;
        [SerializeField] private float speedFactor = 2.0f;

        [Header("Smoothing Parameters (Min Ping)")] 
        [SerializeField] private float minPositionLerpRate = 7f;
        [SerializeField] private float minRotationLerpRate = 20f;
        [SerializeField] private float minVelocityBlendRate = 10f;
        
        [Header("Smoothing Parameters (Max Ping)")] 
        [SerializeField] private float maxPositionLerpRate = 20f;
        [SerializeField] private float maxRotationLerpRate = 20f;
        [SerializeField] private float maxVelocityBlendRate = 10f;

        [Header("Smoothing Parameters (Runtime)")] 
        [SerializeField]private float positionLerpRate;
        [SerializeField]private float rotationLerpRate;
        [SerializeField]private float velocityBlendRate;
        [SerializeField] private float snapThreshold;
        [SerializeField] private float smoothedJitter;


        [Header("Prediction Settings")] 
        [SerializeField] private bool enablePrediction = false;
        [SerializeField] private float maxPredictionTime = 0.2f;

        [Header("Debug")] 
        [SerializeField] private bool showDebug = true;
        [SerializeField] private float averagePing = 0f;
        [SerializeField] private float jitterVariance = 0f;

        private LinkedList<NetPlayerInfo> stateBuffer = new LinkedList<NetPlayerInfo>();
        private NetPlayerInfo targetState;
        private NetPlayerInfo previousState;

        private Queue<float> pingHistory = new Queue<float>();
        private Queue<float> jitterHistory = new Queue<float>();
        private float lastPacketTime;

        public void Start()
        {
            rb = GetComponent<Rigidbody>();
            netEngine = NetworkEngine.Instance();
        }

        private void Update()
        {
            if (rb == null) return;

            positionLerpRate = Mathf.Lerp(minPositionLerpRate, maxPositionLerpRate, Mathf.InverseLerp(100f, 0f, averagePing));
            rotationLerpRate = Mathf.Lerp(minRotationLerpRate, maxRotationLerpRate, Mathf.InverseLerp(100f, 0f, averagePing));
            velocityBlendRate = Mathf.Lerp(minVelocityBlendRate, maxVelocityBlendRate, Mathf.InverseLerp(100f, 0f, averagePing));

            snapThreshold = Mathf.Max(1.5f, averagePing * speedFactor);
            
            UpdateNetworkStatistics();
            InterpolateToTarget();
        }

        private void UpdateNetworkStatistics()
        {
            averagePing = netEngine.RTT;

            if (jitterHistory.Count > 0)
            {
                float sum = 0f;
                foreach (float jitter in jitterHistory)
                    sum += jitter;
                jitterVariance = sum / jitterHistory.Count;
            }

            float alpha = 0.1f; // коэффициент сглаживания (меньше = плавнее)
            smoothedJitter = smoothedJitter * (1f - alpha) + jitterVariance * alpha;

            float safetyMargin = 0.02f;
            
            interpDelay = Mathf.Clamp(averagePing + jitterVariance * 2f + safetyMargin, 0.1f, 0.3f);
        }
        
        private void OnDrawGizmos()
        {
            if (showDebug)
            {
                DrawDebugInfo();
            }
        }

        private void InterpolateToTarget()
        {
            float currentTime = Time.time;
            float renderTime = currentTime - interpDelay;

            NetPlayerInfo interpolatedState = GetInterpolatedState(renderTime);

            if (enablePrediction)
            {
                float predictionTime = Mathf.Min(currentTime - interpolatedState.timestamp, maxPredictionTime);
                Vector3 position = interpolatedState.velocity * predictionTime;
                if (Utils.IsValid(position))
                    interpolatedState.position += position;
            }
            
            float speed = rb.linearVelocity.magnitude;
            float dynamicSnap = Mathf.Max(snapThreshold, speed * interpDelay * 1.5f);
            float distance = Vector3.Distance(transform.position, interpolatedState.position);
            
            
            if (distance > dynamicSnap)
            {
                transform.position = interpolatedState.position;
                transform.rotation = interpolatedState.rotation;
                rb.linearVelocity = interpolatedState.velocity;
            }
            else
            {
                transform.position = Vector3.Lerp(
                    transform.position,
                    interpolatedState.position,
                    positionLerpRate * Time.deltaTime
                    );
                
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    interpolatedState.rotation,
                    rotationLerpRate * Time.deltaTime
                );
                
                rb.linearVelocity = Vector3.Lerp(
                    rb.linearVelocity,
                    interpolatedState.velocity,
                    velocityBlendRate * Time.deltaTime
                );
            }
        }

        private NetPlayerInfo GetInterpolatedState(float targetTime)
        {
            if (stateBuffer.Count == 0)
                return targetState;
            
            NetPlayerInfo from = stateBuffer.First.Value;
            NetPlayerInfo to = stateBuffer.First.Value;
            
            var node = stateBuffer.First;
            while (node?.Next != null)
            {
                if (node.Value.timestamp <= targetTime && targetTime <= node.Next.Value.timestamp)
                {
                    from = node.Value;
                    to = node.Next.Value;
                    break;
                }
                node = node.Next;
            }
            
            if (targetTime < stateBuffer.First.Value.timestamp)
            {
                return stateBuffer.First.Value;
            }
            else if (targetTime > stateBuffer.Last.Value.timestamp)
            {
                return stateBuffer.Last.Value;
            }
            
            float denom = (to.timestamp - from.timestamp);
            float t = denom > Mathf.Epsilon ? Mathf.Clamp01((targetTime - from.timestamp) / denom) : 0f;

            NetPlayerInfo interpolatedState = new NetPlayerInfo();
            interpolatedState.CopyFrom(to);
            interpolatedState.position = Vector3.Lerp(from.position, to.position, t);
            interpolatedState.rotation = Quaternion.Slerp(from.rotation, to.rotation, t);
            interpolatedState.velocity = Vector3.Lerp(from.velocity, to.velocity, t);
            
            return interpolatedState;
        }
        
        private void AddStateToBuffer(NetPlayerInfo newState)
        {
            // вставляем по времени (сортировка)
            var node = stateBuffer.First;
            while (node != null && node.Value.timestamp < newState.timestamp)
                node = node.Next;

            if (node != null)
                stateBuffer.AddBefore(node, newState);
            else
                stateBuffer.AddLast(newState);
            
            while (stateBuffer.Count > maxBufferSize)
            {
                stateBuffer.RemoveFirst();
            }
            
            float cutoffTime = Time.time - interpDelay * 5f;
            while (stateBuffer.Count > 0 && stateBuffer.First.Value.timestamp < cutoffTime)
            {
                stateBuffer.RemoveFirst();
            }
        }
        
        private void UpdateNetworkPing(float packetTime)
        {
            if (lastPacketTime > 0f)
            {
                float jitter = Mathf.Abs(packetTime - lastPacketTime);
                jitterHistory.Enqueue(jitter);
                
                if (jitterHistory.Count > 10)
                    jitterHistory.Dequeue();
            }

            
            /*float estimatedPing = Time.time - packetTime;
            pingHistory.Enqueue(estimatedPing);
            
            if (pingHistory.Count > 10)
                pingHistory.Dequeue();
                */
                
            lastPacketTime = packetTime;
        }
        
        private void DrawDebugInfo()
        {
            if (stateBuffer.Count > 0)
            {
                var node = stateBuffer.First;
                while (node?.Next != null)
                {
                    Debug.DrawLine(node.Value.position, node.Next.Value.position, Color.red, 0.1f);
                    node = node.Next;
                }
                
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(targetState.position, 0.2f);
            }
        }

        public void HandleNewState(NetPlayerInfo newState)
        {
            float currentTime = Time.time;
            newState.timestamp = currentTime;
            AddStateToBuffer(newState);
            previousState = targetState;
            targetState = newState;

            UpdateNetworkPing(currentTime);
        }

        public Rigidbody GetRigidbody()
        {
            return rb;
        }
    }
    
    [Serializable]
    public struct NetPlayerInfo
    {
        public float timestamp;
        public short playerId;
        public string playerName;
        public short RTT;
        public BasicRules.Team team;
        public PlayerState state;
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
        
        public void CopyFrom(NetPlayerInfo other)
        {
            timestamp = other.timestamp;
            playerId = other.playerId;
            if (other.playerName != null && other.playerName.Length > 0)
                playerName = other.playerName;
            RTT = other.RTT;
            team = other.team;
            state = other.state;
            position = other.position;
            velocity = other.velocity;
            rotation = other.rotation;
            cameraPosition = other.cameraPosition;
            cameraRotation = other.cameraRotation;
        }
    }

    [Serializable]
    public static class BasicRules
    {
        public enum Team
        {
            Spectator,
            Prisoner,
            Escaped,
            Police,
        }
    }

    [Serializable]
    public enum PlayerState
    {
        Spectator = 2,
        PlayerAlive,
        PlayerDeath,
    }
}
