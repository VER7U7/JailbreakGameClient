using CustomUtils;
using NetworkDirect.Directors;
using NetworkDirect.Handlers;
using UnityEngine;

namespace NetworkDirect.LocalSynchronizers
{
    public class LocalInputSynchronizer : MonoBehaviour
    {
        private ConnectionManager _connectionManager;
        
        private GameObject _localPlayer;
        private Rigidbody _playerRigidBody;
        private FixedJoystick _joystick;
        private PlayerControllerRB _playerController;
        private CamControl _camControl;

        private GameObject _localCameraPosition;
        
        private long _lastTickTime = 0;
        private long _lastTickRateTime = 0;

        public long actualTicks = 0;
        public long ticksCounter = 0;
        
        //Event Buffering
        private bool _jumpButtonDown = false;
        private bool _sprintButtonDown = false;

        /*public void Start()
        {
            _localPlayer = GameObject.Find("MainPlayer");
            _localCameraPosition = GameObject.Find("Main Camera");
            
            _camControl = _localCameraPosition.GetComponent<CamControl>();
            
            _playerController = _localPlayer.GetComponent<PlayerControllerRB>();
            _joystick = _playerController.joystick;
            _playerRigidBody = _localPlayer.GetComponent<Rigidbody>();
            
            _connectionManager = transform.parent.GetComponent<ConnectionManager>();

            _lastTickTime = NetworkUtils.nanoTime();
        }

        public void Update()
        {
            if (JumpButtonController.buttonDown)
                _jumpButtonDown = true;
            if (SprintButtonController.buttonDown)
                _sprintButtonDown = true;
            
            long now = NetworkUtils.nanoTime();

            while (now - _lastTickTime >= NetworkConstants.NS_PER_SERVER_TICK 
                   && _connectionManager.isRunning 
                   && _connectionManager.currentConnectionState == ConnectionState.Connected)
            {
                actualTicks++;
                ticksCounter++;
                if (now - _lastTickRateTime >= 1_000_000_000L) {
                    Debug.Log("Actual ticks: " + actualTicks);
                    actualTicks = 0;
                    _lastTickRateTime = now;
                }
                
                if (PlayStateDirector.Instance().gameState == GameStateMachine.PlayerAlive) 
                {
                    Vector3 camPos = _localCameraPosition.transform.position;
                    Quaternion camRot = _localCameraPosition.transform.rotation;
                    float cameraOffset = _camControl.offset.z;
                    
                    float horizontal = _joystick.Horizontal, vertical = _joystick.Vertical;
                    
                    bool jumpDown = _jumpButtonDown;
                    bool sprintDown = _sprintButtonDown;
                    _sprintButtonDown = _jumpButtonDown = false;

                    OutgoingLocalInputSyncPacket outgoingPacket = new OutgoingLocalInputSyncPacket(
                        (int)ticksCounter,
                        camPos, camRot, cameraOffset, 
                        horizontal, vertical, jumpDown, sprintDown
                        );
                    _connectionManager.SendOutgoingPacket(outgoingPacket);
                }
                
                _lastTickTime += NetworkConstants.NS_PER_SERVER_TICK;
            }
        }*/

        
    }
}