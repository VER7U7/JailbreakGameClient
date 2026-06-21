using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace NetworkDirect.Directors
{
    [Serializable]
    public enum GameStateMachine
    {
        Connecting, //== spectator but wait to connect to server. (Maybe splash screen)
        Disconnected, //== crash game and go to main menu.
        Spectator, //When player connected to server, always first state of game is spectator.
        PlayerAlive, //When state changed to PlayerAlive == SpawnPlayer
        PlayerDeath,
    }
    
    public class PlayStateDirector : MonoBehaviour
    {
        [FormerlySerializedAs("GameState")] 
        public short playerId;
        public GameStateMachine gameState = GameStateMachine.Connecting;
        public DisconnectReason disconnectReason = DisconnectReason.TimeOut;
        public short playerTeamID = 0;
        
        private static PlayStateDirector _instance;

        public static PlayStateDirector Instance()
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<PlayStateDirector>();
                //if instance still equals null - game scene not loaded or in critical error
            } 
            return _instance;
        }
    }
}