using DefaultNamespace.NetworkDirect.Gameplay.Entity;
using NetworkDirect;
using NetworkDirect.Directors;
using UnityEngine;

namespace DefaultNamespace.NetworkDirect.Gameplay.Directors
{
    public class PlayerPoolDirector : MonoBehaviour
    {
        public NetPlayer[] players = new NetPlayer[NetworkConstants.SERVER_MAX_PLAYERS];

        public void AddPlayer(NetPlayerInfo player)
        {
            if (player.playerId < 0 || player.playerId >= players.Length || PlayStateDirector.Instance().playerId == player.playerId)
                return;

            if (players[player.playerId] != null)
                return;
            
            GameObject newPlayer = Instantiate(Resources.Load("NetworkPlayer/NetPlayer") as GameObject, transform);
            newPlayer.name = player.playerId.ToString();
            newPlayer.transform.position = player.position;
            newPlayer.transform.rotation = player.rotation;
            NetPlayer netPlayer = newPlayer.AddComponent<NetPlayer>();
            netPlayer.HandleNewState(player);
            
            players[player.playerId] = netPlayer;
        }

        public void DeletePlayer(short playerID)
        {
            if (playerID < 0 || playerID >= players.Length || PlayStateDirector.Instance().playerId == playerID)
                return;
            
            GameObject player = players[playerID].gameObject;
            if (player == null)
                return;
            
            Destroy(player);
            
            players[playerID] = null;
        }


        public void SyncPlayer(NetPlayerInfo player)
        {
            if (player.playerId < 0 || player.playerId >= players.Length || PlayStateDirector.Instance().playerId == player.playerId)
                return;
            
            NetPlayer netPlayer = players[player.playerId];
            if (netPlayer == null)
                return;
            
            netPlayer.HandleNewState(player);
            netPlayer.transform.position = player.position;
            netPlayer.transform.rotation = player.rotation;
            if (netPlayer.GetComponent<Rigidbody>() != null) //
                netPlayer.GetComponent<Rigidbody>().linearVelocity = player.velocity;
        }
    }
}