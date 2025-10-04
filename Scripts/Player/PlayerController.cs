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
using NetworkDirect.Handlers;
using UnityEngine.Serialization;

public class PlayerControllerRB : MonoBehaviour
{
    [Header("Components")]
    private Rigidbody _rb;
    private Animator _animator;
    // Предполагается, что FixedJoystick - это ваш скрипт для джойстика
    public FixedJoystick joystick; 
    public GameObject playerCamera; // Изменено с 'camera' на 'playerCamera' для ясности
    private CamControl _cameraControl;
    // public AnimPool animPool; // Если AnimPool все еще нужен, раскомментируйте и настройте

    [Header("Movement Settings")] 
    [SerializeField] private float jumpDownDelay = 0.5f;
    [SerializeField] private float walkSpeed = 5.0f;
    [SerializeField] private float sprintSpeed = 8.0f;
    [SerializeField] private float jumpForce = 300f;
    [SerializeField] private float rotationSpeed = 10.0f;
    [SerializeField] private float groundCheckDistance = 1.1f; // Расстояние для проверки земли
    public LayerMask groundLayer; // Слой, который считается землей

    [Header("Input Values")]
#if UNITY_ANDROID
    public float serverJumpDelayTime;
    public float jumpDownDelayTime;
    public float sprintDownTime;
#endif
    public float _horizontalInput;
    public float _verticalInput;

    [Header("Animation")]
    // public int currentAnimID = 0; // Если AnimPool все еще нужен, раскомментируйте
    
    [Header("Player State")]
    [FormerlySerializedAs("_isGrounded")] 
    public bool isGrounded;
    public bool serverIsGrounded;
    [FormerlySerializedAs("_notGroundedTime")]
    public float notGroundedTime;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _animator = GetComponentInChildren<Animator>();
        _cameraControl = playerCamera.GetComponent<CamControl>();

        // Замораживаем вращение Rigidbody, чтобы избежать нежелательного вращения из-за физики
        _rb.freezeRotation = true; 
    }

    private void Start()
    {
        // if (animPool != null && currentAnimID > 0)
        //     animPool.SetAnimationPack(_animator, currentAnimID - 1);
        Time.fixedDeltaTime = 1f / 64;
    }

    private void Update()
    {
        HandleInput();
        UpdateAnimationParameters();
    }

    private void FixedUpdate()
    {
        CheckGroundStatus();
        HandleMovement();
        HandleJump();
    }

    private void HandleInput()
    {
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
#endif

#if UNITY_ANDROID
        
        if (SprintButtonController.buttonDown)
            sprintDownTime += Time.deltaTime;
        else
            sprintDownTime = 0;

        if (jumpDownDelayTime > 0)
            jumpDownDelayTime -= Time.deltaTime;
        
        if (joystick != null)
        {
            _horizontalInput = joystick.Horizontal;
            _verticalInput = joystick.Vertical;
        }
        
        /*_horizontalInput = Input.GetAxis("Horizontal");
        _verticalInput = Input.GetAxis("Vertical");
        
        if (SprintButtonController.buttonDown)
            sprintDownTime += Time.deltaTime;
        else
            sprintDownTime = 0;

        if (jumpDownDelayTime > 0)
            jumpDownDelayTime -= Time.deltaTime;*/

#endif
    }

    private void CheckGroundStatus()
    {
        // Используем Raycast для более точной проверки земли
        isGrounded = Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, groundCheckDistance + 0.1f, groundLayer);

        if (!isGrounded)
        {
            notGroundedTime += Time.fixedDeltaTime;
        }
        else
        {
            notGroundedTime = 0f;
        }
        _animator.SetBool("jumpState", notGroundedTime > 0.15f);
    }

    public void Reconciliate(int activationTick, int currentTick, ref FootInputState[] footInputStates, ref FootPlayerState[] footPlayerStates
            ,Vector3 serverPosition, Vector3 serverVelocity, Quaternion serverRotation)
    {
        transform.position = serverPosition;
        _rb.linearVelocity = serverVelocity;

        Physics.simulationMode = SimulationMode.Script;
        

        while (activationTick <= currentTick)
        {
            FootInputState inputState = footInputStates[(activationTick) % footInputStates.Length];
        
            SimulatePlayerMovement(inputState);
            
            Physics.Simulate(Time.fixedDeltaTime);
            
            footPlayerStates[(activationTick) % footPlayerStates.Length].position = transform.position;
            footPlayerStates[(activationTick) % footPlayerStates.Length].rotation = transform.rotation;
            
            if (_cameraControl != null)
            {
                _cameraControl.transform.position = _cameraControl.target.position + _cameraControl.transform.rotation * _cameraControl.offset;
            }
            
            activationTick++;
        }
        
        // Возвращаем режим симуляции в норму и применяем конечную позицию
        Physics.simulationMode = SimulationMode.FixedUpdate;
    }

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
        
    }

    private void HandleMovement()
    {
        // Получаем направление движения относительно камеры
        float yaw = playerCamera.transform.rotation.eulerAngles.y;
        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        
        Vector3 cameraForward = yawRotation * Vector3.forward;
        Vector3 cameraRight = yawRotation * Vector3.right;

        cameraForward.y = 0; // Игнорируем вертикальную составляющую камеры
        cameraRight.y = 0;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection = cameraForward * _verticalInput + cameraRight * _horizontalInput;
        moveDirection.Normalize(); // Нормализуем, чтобы диагональное движение не было быстрее

        float currentSpeed = sprintDownTime != 0 ? sprintSpeed : walkSpeed;
        
        // Применяем силу к Rigidbody для движения
        Vector3 targetVelocity = moveDirection * currentSpeed;
        targetVelocity.y = _rb.linearVelocity.y; // Сохраняем вертикальную скорость (гравитацию, прыжок)

        _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, targetVelocity, Time.fixedDeltaTime * 10f); // Плавное изменение скорости

        // Вращение персонажа в направлении движения
        if (moveDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            _rb.rotation = Quaternion.Slerp(
                _rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            );
        }
    }

    private void HandleJump()
    {
        if (JumpButtonController.buttonDown 
            && jumpDownDelayTime <= 0f
            && serverJumpDelayTime <= 0f 
            && isGrounded 
            && serverIsGrounded)
        {
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpDownDelayTime = jumpDownDelay; // Сбрасываем флаг прыжка
        }
    }

    private void UpdateAnimationParameters()
    {
        // Скорость для анимации
        Vector3 flatVelocity = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);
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
        if (sprintDownTime != 0)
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

        _animator.SetFloat("bodyY", Mathf.Lerp(_animator.GetFloat("bodyY"), (sprintDownTime != 0 ? 2f : 1f) * (currentMagnitude < 0.15f ? 0 : 1), Time.deltaTime * 10f));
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

#if UNITY_ANDROID
#endif

    public Rigidbody GetRigidbody()
    {
        return _rb;
    }
}
