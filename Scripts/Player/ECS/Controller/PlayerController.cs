using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.ConstrainedExecution;
using System.Threading;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime.Tree;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.UIElements;
using CustomUtils;
using NetworkDirect;
using NetworkDirect.Handlers;
using Player.ECS.Component;
using Player.ECS.System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine.Serialization;

public class PlayerControllerRB : MonoBehaviour
{
    [Header("Components")]
    private Animator _animator;
    public FixedJoystick joystick; 
    public GameObject playerCamera; 
    private CamControl _cameraControl;
    // public AnimPool animPool; // Если AnimPool все еще нужен, раскомментируйте и настройте

    [Header("Movement Settings")] 
    [SerializeField] private float jumpDownDelay = 0.5f;
    [SerializeField] private float walkSpeed = 5.0f;
    [SerializeField] private float sprintSpeed = 8.0f;
    [SerializeField] private float jumpForce = 300f;
    [SerializeField] private float rotationSpeed = 10.0f;
    [SerializeField] private float groundCheckDistance = 1.1f; 

    [Header("Input Values")]
    public float serverJumpDelayTime;
    public bool jumpPressed = false;
    public bool sprintDown = false;
    public float _horizontalInput;
    public float _verticalInput;

    [Header("Animation")]
    // public int currentAnimID = 0; 
    
    [Header("Player State")]
    [FormerlySerializedAs("_isGrounded")] 
    public bool isGrounded;
    public bool serverIsGrounded;
    [FormerlySerializedAs("_notGroundedTime")]
    public float notGroundedTime;
    
    //[ECS]
    private Entity _playerEntity;
    private EntityManager _entityManager;
    
    private World defaultWorld;
    
    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _cameraControl = playerCamera.GetComponent<CamControl>();
        
        _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
    }

    private void Start()
    {
        // if (animPool != null && currentAnimID > 0)
        //     animPool.SetAnimationPack(_animator, currentAnimID - 1);
        Time.fixedDeltaTime = 1f / 64;
        
        defaultWorld = World.DefaultGameObjectInjectionWorld;
    }

    private void Update()
    {
        if (_playerEntity == Entity.Null)
        {
            using var query = _entityManager.CreateEntityQuery(typeof(PlayerInputComponent));
            NativeArray<Entity> findEntities = query.ToEntityArray(Allocator.Temp);
            if (findEntities.Length > 0)
            {
                _playerEntity = findEntities[0];
                Debug.Log("Player entity found.");
            }
        }
        
        HandleInput();
        UpdateAnimationParameters();
    }

    private void LateUpdate()
    {
        UpdateVisualPosition();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + new Vector3(0,(1f + 0.1f) * -1,0));
    }

    private void FixedUpdate()
    {
        /*CheckGroundStatus();
        HandleJump();*/
    }

    private void HandleInput()
    {
        if (_playerEntity == Entity.Null) return;
        
#if UNITY_STANDALONE
        _horizontalInput = Input.GetAxis("Horizontal");
        _verticalInput = Input.GetAxis("Vertical");

        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpInputDown = true;
        }
        if (Input.GetKeyUp(KeyCode.Space))
        {
            jumpInputDown = false;
        }

        sprintInputDown = Input.GetKey(KeyCode.LeftShift);
        
        
        /*_horizontalInput = Input.GetAxis("Horizontal");
        _verticalInput = Input.GetAxis("Vertical");
        
        if (SprintButtonController.buttonDown)
            sprintDownTime += Time.deltaTime;
        else
            sprintDownTime = 0;

        if (jumpDownDelayTime > 0)
            jumpDownDelayTime -= Time.deltaTime;*/
#endif

#if UNITY_ANDROID //|| UNITY_IOS
        
        if (SprintButtonController.buttonDown)
            sprintDown = true;
        else
            sprintDown = false;
        
        PlayerInputComponent inputComponent = _entityManager.GetComponentData<PlayerInputComponent>(_playerEntity);
        jumpPressed = inputComponent.jumpPressed;

        if (JumpButtonController.buttonDown)
            jumpPressed = true;
        
        if (joystick != null)
        {
            _horizontalInput = joystick.Horizontal;
            _verticalInput = joystick.Vertical;
        }
        
        float3 cameraPosition = playerCamera.transform.position;
        quaternion cameraRotation = playerCamera.transform.rotation;

        _entityManager.SetComponentData(_playerEntity, new PlayerInputComponent()
        {
            cameraPosition = cameraPosition,
            cameraRotation = cameraRotation,
            direction = new float2(_horizontalInput, _verticalInput),
            jumpPressed = jumpPressed,
            sprintPressed = sprintDown,
        });
#endif
    }

    IEnumerator ReconciliationResultCopy(int activationTick, int currentTick, PlayerRollbackSystem rollbackSystem, FootInputState[] footInputStates, FootPlayerState[] footPlayerStates)
    {
        while (!rollbackSystem.IsSyncReady.Value)
            yield return null;
        
        
        for (int i = activationTick; i <= currentTick; i++)
        {
            FootPlayerState playerState = rollbackSystem.playerHistory[i];
            FootInputState inputState = rollbackSystem.inputHistory[i];
                
            rollbackSystem.inputHistory[i] = footInputStates[i];
            rollbackSystem.playerHistory[i] = footPlayerStates[i];
                
            footInputStates[i] = inputState;
            footPlayerStates[i] = playerState;
        }
    }
    
    public void Reconciliate(int activationTick, int currentTick, ref FootInputState[] footInputStates, ref FootPlayerState[] footPlayerStates
            ,Vector3 serverPosition, Vector3 serverVelocity, Quaternion serverRotation)
    {
        var playerRollbackSystem = World.DefaultGameObjectInjectionWorld.GetExistingSystemManaged<PlayerRollbackSystem>();

        if (playerRollbackSystem.IsSyncReady.Value)
        {
            for (int i = activationTick; i <= currentTick; i++)
            {
                FootPlayerState playerState = playerRollbackSystem.playerHistory[i];
                FootInputState inputState = playerRollbackSystem.inputHistory[i];
                
                playerRollbackSystem.inputHistory[i] = footInputStates[i];
                playerRollbackSystem.playerHistory[i] = footPlayerStates[i];
                
                footInputStates[i] = inputState;
                footPlayerStates[i] = playerState;
            }

            playerRollbackSystem.IsSyncReady.Value = false;

            PlayerRollbackComponent rollback = new PlayerRollbackComponent()
            {
                activationTick = activationTick,
                currentTick = currentTick,
                serverPosition = serverPosition,
                serverVelocity = serverVelocity,
                serverRotation = serverRotation
            };
            
            
            if (_entityManager.HasComponent<PlayerRollbackComponent>(_playerEntity))
                _entityManager.SetComponentData(_playerEntity, rollback);
            else
                _entityManager.AddComponentData(_playerEntity, rollback);

            StartCoroutine(ReconciliationResultCopy(activationTick, currentTick, playerRollbackSystem, footInputStates, footPlayerStates));
        }
        
    }

    public LocalTransform GetTransform()
    {
        return _entityManager.GetComponentData<LocalTransform>(_playerEntity);
    }

    public PlayerInputComponent GetPlayerInputComponent()
    {
        return _entityManager.GetComponentData<PlayerInputComponent>(_playerEntity);
    }
    
    public PlayerComponent GetPlayerComponent()
    {
        return _entityManager.GetComponentData<PlayerComponent>(_playerEntity);
    }

    /*
    private void SimulatePlayerMovement(FootInputState footInputStates)
    {
        FootInputState inputState = footInputStates;
            
        Vector3 cameraForward = inputState.cameraRotation * Vector3.forward;
        Vector3 cameraRight = inputState.cameraRotation * Vector3.right;

        cameraForward.y = 0;
        cameraRight.y = 0;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection = cameraForward * inputState.verticalAxis + cameraRight * inputState.horizontalAxis;
        moveDirection.Normalize();

        float currentSpeed = inputState.sprintButtonDown ? sprintSpeed : walkSpeed;
            
        Vector3 targetVelocity = moveDirection * currentSpeed;
        targetVelocity.y = _rb.linearVelocity.y; 

        _rb.linearVelocity = targetVelocity;
        
    }*/

    private void UpdateVisualPosition()
    {
        if (_playerEntity == Entity.Null) return;
        
        var localToWorld = _entityManager.GetComponentData<LocalToWorld>(_playerEntity);
        transform.position = localToWorld.Position;
        transform.rotation = localToWorld.Rotation;

        _cameraControl.Step();
    }

    public float3 GetLinearVelocity()
    {
        if (_playerEntity == Entity.Null) return 0;
        
        PhysicsVelocity velocity = _entityManager.GetComponentData<PhysicsVelocity>(_playerEntity);
        return velocity.Linear;
    }

    public PlayerComponent GetPlayerData()
    {
        if (_playerEntity == Entity.Null) return new PlayerComponent();
        
        PlayerComponent inputComponent = _entityManager.GetComponentData<PlayerComponent>(_playerEntity);
        return inputComponent;
    }

    private void UpdateAnimationParameters()
    {
        if (_playerEntity == Entity.Null) return;
        
        PhysicsVelocity velocity = _entityManager.GetComponentData<PhysicsVelocity>(_playerEntity);
        PlayerComponent playerData = _entityManager.GetComponentData<PlayerComponent>(_playerEntity);
        
        _animator.SetBool("jumpState", playerData.notGroundedTime > 0.05f);
        
        Vector3 flatVelocity = new Vector3(velocity.Linear.x, 0, velocity.Linear.z);
        float currentMagnitude = flatVelocity.magnitude;

        // Нормализуем ввод для анимации, чтобы получить значения от -1 до 1
        // Умножаем на 2, если бег, чтобы анимация была быстрее
        float animX = Mathf.Lerp(_animator.GetFloat("x"), _horizontalInput, Time.deltaTime * 10f);
        float animY = Mathf.Lerp(_animator.GetFloat("y"), _verticalInput, Time.deltaTime * 10f);

        // Учитываем скорость, чтобы анимация прекращалась при остановке
        if (currentMagnitude < 0.15f) 
        {
            animX = 0;
            animY = 0;
        }
        
        // Корректировка скорости анимации при спринте
        if (sprintDown)
        {
            animX *= 2f;
            animY *= 2f;
        }

        _animator.SetFloat("x", animX);
        _animator.SetFloat("y", animY);
        
        // Анимация вращения тела относительно камеры
        Vector3 characterForward = transform.forward;
        Vector3 cameraForward = playerCamera.transform.forward;

        Vector3 cameraForwardFlat = new Vector3(cameraForward.x, 0, cameraForward.z).normalized;
        Vector3 characterForwardFlat = new Vector3(characterForward.x, 0, characterForward.z).normalized; // Используем _rb.rotation

        float angle = Vector3.SignedAngle(characterForwardFlat, cameraForwardFlat, Vector3.up);
        _animator.SetFloat("bodyX", NormalizeAngle(angle));

        float cameraVerticalAngle = Vector3.Angle(Vector3.up, cameraForward);
        _animator.SetFloat("bodyZ", Mathf.InverseLerp(0, 170, cameraVerticalAngle));

        _animator.SetFloat("bodyY", Mathf.Lerp(_animator.GetFloat("bodyY"), (sprintDown ? 2f : 1f) * (currentMagnitude < 0.15f ? 0 : 1), Time.deltaTime * 10f));
    }

    // Вспомогательная функция для нормализации угла
    private float NormalizeAngle(float angle)
    {
        if (angle >= -90f && angle <= 90f)
        {
            return angle / 90f;
        }
        else
        {
            if (angle > 90f)
            {
                return (180f - angle) / 90f;
            }
            else
            {
                return (-180f - angle) / 90f;
            }
        }
    }

    // --- Функции для взаимодействия с машиной (если они еще актуальны) ---
    public void OnSitCar()
    {
        // Предполагается, что персонаж отключается при посадке в машину
        GetComponentInChildren<SkinnedMeshRenderer>().enabled = false;
        // _rb.isKinematic = true; // Отключаем физику, если персонаж не должен двигаться
        // GetComponent<Collider>().enabled = false; // Отключаем коллайдер
    }

    public void OnExitCar()
    {
        // Включаем обратно при выходе
        GetComponentInChildren<SkinnedMeshRenderer>().enabled = true;
        // _rb.isKinematic = false; // Включаем физику обратно
        // GetComponent<Collider>().enabled = true; // Включаем коллайдер
    }
}
