using NetworkDirect.Directors;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class SpawnHandler : NetworkHandler
    {
        public SpawnHandler() : base(IncomingPacketType.ClientSpawn)
        { }


        public override void OnHandle(IncomingPacketData data)
        {
            IncomingSpawnPacket spawnPacket = data as IncomingSpawnPacket;
            GameObject localPlayer = GameObject.Find("MainPlayer");
            
            if (spawnPacket == null) return;
            if (localPlayer == null) return;
            
            PlayStateDirector.Instance().gameState = GameStateMachine.PlayerAlive;
            PlayStateDirector.Instance().playerTeamID = spawnPacket.TeamID;
            Debug.Log("Change game state to PlayerAlive");
            localPlayer.transform.position = spawnPacket.Position;
            localPlayer.transform.rotation = spawnPacket.Rotation;
        }
    }
}