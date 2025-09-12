using System;
using UnityEngine;

namespace DefaultNamespace.NetworkDirect.Gameplay.Entity
{
    public class NetPlayer : MonoBehaviour
    {
        [Header("Runtime")]
        public Rigidbody rigidbody;

        [Header("Net")] 
        public NetPlayerInfo info;
        
        public void Start()
        {
            rigidbody = GetComponent<Rigidbody>();
        }
    }
    
    [Serializable]
    public struct NetPlayerInfo
    {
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