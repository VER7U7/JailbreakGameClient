using System;
using System.Collections.Generic;
using CustomUtils;
using NetworkDirect.Directors;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    [Serializable]
    public struct FootInputState
    {
        public int tick;
        public Vector3 cameraPosition;
        public Quaternion cameraRotation;
        public float cameraOffset;
        public float horizontalAxis, verticalAxis;
        public bool jumpButtonDown;
        public bool sprintButtonDown;

        public FootInputState(int tick, Vector3 cameraPosition, Quaternion cameraRotation, float cameraOffset,
            float horizontalAxis, float verticalAxis, bool jumpButtonDown, bool sprintButtonDown)
        {
            this.tick = tick;
            this.cameraPosition = cameraPosition;
            this.cameraRotation = cameraRotation;
            this.cameraOffset = cameraOffset;
            this.horizontalAxis = horizontalAxis;
            this.verticalAxis = verticalAxis;
            this.jumpButtonDown = jumpButtonDown;
            this.sprintButtonDown = sprintButtonDown;
        }
    }

    [Serializable]
    public struct FootPlayerState
    {
        public int tick;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public bool isGrounded;
        public float jumpDelayTime;

        public FootPlayerState(int tick, Vector3 pos, Quaternion rot, Vector3 vel, bool grounded, float jumpDelay)
        {
            this.tick = tick;
            position = pos;
            rotation = rot;
            velocity = vel;
            isGrounded = grounded;
            jumpDelayTime = jumpDelay;
        }
    }


    public class PlayerSyncFootHandler : NetworkHandler
    {
        private ConnectionManager _connectionManager;

        [SerializeField] private FixedJoystick _joystick;
        [SerializeField] private PlayerControllerRB _playerController;
        [SerializeField] private CamControl _camControl;
        [SerializeField] private GameObject _localCamera;

        private long _lastTickTime = 0;
        private long _lastSecondTickTime = 0;

        //Event buffering
        private bool _jumpButtonDown = false;
        private bool _sprintButtonDown = false;

        [Header("Settings")] 
        [SerializeField] private float reconThreshold = 0.4f;
        [SerializeField] private float reconThresholdAtSprint = 0.6f;
        [SerializeField] private float reconThresholdAtJump = 0.6f;

        [Header("Lists")] [SerializeField] private FootInputState[] footInputStates = new FootInputState[1024];
        [SerializeField] private FootPlayerState[] footPlayerStates = new FootPlayerState[1024];

        [Header("Debug")] [SerializeField] private long actualTicks = 0;
        [SerializeField] private long ticksCounter = 1;

        [SerializeField] private bool showDebug = false;
        [SerializeField] private long syncPacketsCount = 0;
        [SerializeField] private float averagePing = 0f;
        [SerializeField] private float jitterVariance = 0f;


        public void Start()
        {
            _playerController = GameObject.Find("MainPlayer").GetComponent<PlayerControllerRB>();
            _localCamera = GameObject.Find("Main Camera");
            _camControl = _localCamera.GetComponent<CamControl>();
            _joystick = _playerController.joystick;

            _connectionManager = transform.parent.GetComponent<ConnectionManager>();
            _lastTickTime = NetworkUtils.nanoTime();
        }

        public void FixedUpdate()
        {
            if (_connectionManager.isRunning && _connectionManager.currentConnectionState == ConnectionState.Connected)
            {
                long currentTime = NetworkUtils.nanoTime();

                actualTicks++;
                ticksCounter++;

                if (currentTime - _lastSecondTickTime >= 1_000_000_000L)
                {
                    Debug.Log($"Local foot Sync ticks: {actualTicks}");
                    actualTicks = 0;
                    _lastSecondTickTime = currentTime;
                }


                if (PlayStateDirector.Instance().gameState == GameStateMachine.PlayerAlive)
                {
                    FootInputState footInput = new FootInputState(
                        (int)ticksCounter,
                        _localCamera.transform.position,
                        _localCamera.transform.rotation,
                        _camControl.offset.z,
                        _playerController._horizontalInput,
                        _playerController._verticalInput,
                        _jumpButtonDown,
                        _sprintButtonDown
                    );
                    _sprintButtonDown = _jumpButtonDown = false;

                    FootPlayerState playerState = new FootPlayerState(
                        (int)ticksCounter,
                        _playerController.transform.position,
                        _playerController.transform.rotation,
                        _playerController.GetRigidbody().linearVelocity,
                        _playerController.isGrounded,
                        _playerController.jumpDownDelayTime
                    );

                    footInputStates[ticksCounter % footInputStates.Length] = footInput;
                    footPlayerStates[ticksCounter % footPlayerStates.Length] = playerState;

                    OutgoingLocalInputSyncPacket outgoingPacket = new OutgoingLocalInputSyncPacket(
                        (int)ticksCounter,
                        footInput.cameraPosition, footInput.cameraRotation, footInput.cameraOffset,
                        footInput.horizontalAxis, footInput.verticalAxis, footInput.jumpButtonDown,
                        footInput.sprintButtonDown
                    );
                    _connectionManager.SendOutgoingPacket(outgoingPacket);
                }

                _lastTickTime += NetworkConstants.NS_PER_SERVER_TICK;
            }
        }

        public void Update()
        {
            if (JumpButtonController.buttonDown)
                _jumpButtonDown = true;
            if (SprintButtonController.buttonDown)
                _sprintButtonDown = true;

            /*

            while (currentTime - _lastTickTime >= NetworkConstants.NS_PER_SERVER_TICK
                   && _connectionManager.isRunning && _connectionManager.currentConnectionState == ConnectionState.Connected)
            {




            }*/
        }


        private void OnDrawGizmos()
        {
            if (showDebug)
            {
                DrawDebugInfo();
            }
        }

        private void DrawDebugInfo()
        {
        }

        public PlayerSyncFootHandler() : base(IncomingPacketType.PlayerSyncFoot)
        {
        }

        public override void OnHandle(IncomingPacketData data)
        {
            IncomingPlayerSyncFootPacket incomingData = data as IncomingPlayerSyncFootPacket;
            if (incomingData == null)
            {
                Debug.LogWarning("[PlayerSyncFootHandler] Received invalid packet data!");
                return;
            }

            float currentNanoTime = NetworkUtils.nanoTime();

            Vector3 position = incomingData.Position;
            Quaternion rotation = incomingData.Rotation;
            Vector3 velocity = incomingData.Velocity;

            if (!Utils.IsValid(position))
            {
                Debug.LogWarning("[PlayerSyncFootHandler] Received invalid position!");
                return;
            }

            if (!Utils.IsValid(velocity))
            {
                Debug.LogWarning("[PlayerSyncFootHandler] Received invalid position!");
                return;
            }

            _playerController.serverJumpDelayTime = incomingData.JumpDelayTime;
            _playerController.serverIsGrounded = incomingData.IsGrounded;

            int lastReceivedTick = Math.Max(incomingData.LastReceivedTick - 1, 1);
            FootInputState inputStateByTick =
                footInputStates[(lastReceivedTick) % footInputStates.Length];
            FootPlayerState playerStateByTick =
                footPlayerStates[(lastReceivedTick) % footPlayerStates.Length];

            /*Vector3 playerStatePos = new Vector3(playerStateByTick.position.x, 0, playerStateByTick.position.y);
            Vector3 serverPos = new Vector3(position.x, 0, position.y);*/
            float currentThreshold = inputStateByTick.sprintButtonDown ? reconThresholdAtSprint :
                                        inputStateByTick.jumpButtonDown ? reconThresholdAtJump : reconThreshold;

            if (Vector3.Distance(playerStateByTick.position, position) > currentThreshold)
            {
                Debug.Log(lastReceivedTick + " " + ticksCounter);
                Debug.Log($"Position: {position}; Rotation: {rotation.eulerAngles}; Velocity: {velocity};");
                Debug.Log($"Position: {playerStateByTick.position}; Rotation: {playerStateByTick.rotation.eulerAngles}; Velocity: {playerStateByTick.velocity};");
                Debug.Log("Reconciliation!");
                _playerController.Reconciliate(lastReceivedTick,
                    (int)ticksCounter,
                    ref footInputStates,
                    ref footPlayerStates,
                    position, velocity, rotation);
            }
            /*else
            {
                _playerController.GetRigidbody().position = Vector3.Lerp(_playerController.transform.position, position, 0.1f);
                _playerController.GetRigidbody().linearVelocity = Vector3.Lerp(_playerController.GetRigidbody().linearVelocity, velocity, 0.1f);
            }*/

            syncPacketsCount++;
        }
    }
}