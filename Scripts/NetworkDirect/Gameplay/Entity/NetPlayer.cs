using System;
using System.Collections.Generic;
using UnityEngine;

namespace DefaultNamespace.NetworkDirect.Gameplay.Entity
{
    public class NetPlayer : MonoBehaviour
    {
        [Header("Runtime")] public Rigidbody rigidbody;

        [Header("Interpolation settings")] 
        [SerializeField] private float interpDelay = 0.1f;
        [SerializeField] private float snapThreshold = 2.0f;
        [SerializeField] private int maxBufferSize = 10;

        [Header("Smoothing Parameters")] 
        [SerializeField] private float positionLerpRate = 7f;
        [SerializeField] private float rotationLerpRate = 20f;
        [SerializeField] private float velocityBlendRate = 10f;

        [Header("Prediction Settings")] 
        [SerializeField] private bool enablePrediction = true;
        [SerializeField] private float maxPredictionTime = 0.2f;

        [Header("Debug")] 
        [SerializeField] private bool showDebug = true;
        [SerializeField] private float averagePing = 0f;
        [SerializeField] private float jitterVariance = 0f;

        private List<NetPlayerInfo> stateBuffer = new List<NetPlayerInfo>();
        private NetPlayerInfo targetState;
        private NetPlayerInfo previousState;

        private Queue<float> pingHistory = new Queue<float>();
        private Queue<float> jitterHistory = new Queue<float>();
        private float lastPacketTime;

        public void Start()
        {
            rigidbody = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (rigidbody == null) return;

            UpdateNetworkStatistics();
            InterpolateToTarget();
        }

        private void UpdateNetworkStatistics()
        {
            if (pingHistory.Count > 0)
            {
                float sum = 0f;
                foreach (float ping in pingHistory)
                    sum += ping;
                averagePing /= pingHistory.Count;
            }

            if (jitterHistory.Count > 0)
            {
                float sum = 0f;
                foreach (float jitter in jitterHistory)
                    sum += jitter;
                jitterVariance = sum / jitterHistory.Count;
            }

            interpDelay = Mathf.Clamp(averagePing + jitterVariance * 2f, 0.05f, 0.3f);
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
                interpolatedState.position += interpolatedState.velocity * predictionTime;
            }
            
            float distance = Vector3.Distance(transform.position, interpolatedState.position);

            if (distance > snapThreshold)
            {
                transform.position = interpolatedState.position;
                transform.rotation = interpolatedState.rotation;
                rigidbody.linearVelocity = interpolatedState.velocity;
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
                
                rigidbody.linearVelocity = Vector3.Lerp(
                    rigidbody.linearVelocity,
                    interpolatedState.velocity,
                    velocityBlendRate * Time.deltaTime
                );
            }
        }

        private NetPlayerInfo GetInterpolatedState(float targetTime)
        {
            if (stateBuffer.Count == 0)
                return targetState;
            
            NetPlayerInfo from = stateBuffer[0];
            NetPlayerInfo to = stateBuffer[0];
            
            for (int i = 0; i < stateBuffer.Count - 1; i++)
            {
                if (stateBuffer[i].timestamp <= targetTime && targetTime <= stateBuffer[i + 1].timestamp)
                {
                    from = stateBuffer[i];
                    to = stateBuffer[i + 1];
                    break;
                }
            }
            
            if (targetTime < stateBuffer[0].timestamp)
            {
                return stateBuffer[0];
            }
            else if (targetTime > stateBuffer[stateBuffer.Count - 1].timestamp)
            {
                return stateBuffer[stateBuffer.Count - 1];
            }
            
            float t = Mathf.Clamp01((targetTime - from.timestamp) / (to.timestamp - from.timestamp));

            NetPlayerInfo interpolatedState = new NetPlayerInfo();
            interpolatedState.CopyFrom(to);
            interpolatedState.position = Vector3.Lerp(from.position, to.position, t);
            interpolatedState.rotation = Quaternion.Slerp(from.rotation, to.rotation, t);
            interpolatedState.velocity = Vector3.Lerp(from.velocity, to.velocity, t);
            
            return interpolatedState;
        }
        
        private void AddStateToBuffer(NetPlayerInfo newState)
        {
            stateBuffer.Add(newState);
            
            stateBuffer.Sort((a, b) => a.timestamp.CompareTo(b.timestamp));
            
            while (stateBuffer.Count > maxBufferSize)
            {
                stateBuffer.RemoveAt(0);
            }
            
            float cutoffTime = Time.time - interpDelay * 3f;
            stateBuffer.RemoveAll(state => state.timestamp < cutoffTime);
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

            float estimatedPing = Time.time - packetTime;
            pingHistory.Enqueue(estimatedPing);
            
            if (pingHistory.Count > 10)
                pingHistory.Dequeue();
                
            lastPacketTime = packetTime;
        }
        
        private void DrawDebugInfo()
        {
            if (stateBuffer.Count > 0)
            {
                for (int i = 0; i < stateBuffer.Count - 1; i++)
                {
                    Debug.DrawLine(stateBuffer[i].position, stateBuffer[i + 1].position, Color.red, 0.1f);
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