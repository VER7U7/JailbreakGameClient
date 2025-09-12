using System;
using System.Collections.Generic;
using UnityEngine;

namespace NetworkDirect.Handlers
{
    public class PlayerSyncHandler : NetworkHandler
    {
        [Header("Interpolation Settings")]
        [SerializeField] private float interpDelay = 0.1f;
        [SerializeField] private float snapThreshold = 2.0f; // Если расстояние больше - телепортируем
        [SerializeField] private int maxBufferSize = 20; // Максимум состояний в буфере
        
        [Header("Smoothing Parameters")]
        [SerializeField] private float positionLerpRate = 7f;
        [SerializeField] private float rotationLerpRate = 20f;
        [SerializeField] private float velocityBlendRate = 10f;
        
        [Header("Prediction Settings")]
        [SerializeField] private bool enablePrediction = true;
        [SerializeField] private float maxPredictionTime = 0.2f;
        
        [Header("Debug")]
        [SerializeField] private bool showDebug = false;
        [SerializeField] private long syncPacketsCount = 0;
        [SerializeField] private float averagePing = 0f;
        [SerializeField] private float jitterVariance = 0f;

        // Структура для хранения состояния игрока
        private struct PlayerState
        {
            public float timestamp;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 velocity;
            public bool isGrounded;
            public float jumpDelayTime;
            
            public PlayerState(float time, Vector3 pos, Quaternion rot, Vector3 vel, bool grounded, float jumpDelay)
            {
                timestamp = time;
                position = pos;
                rotation = rot;
                velocity = vel;
                isGrounded = grounded;
                jumpDelayTime = jumpDelay;
            }
        }

        // Буфер состояний для интерполяции
        private List<PlayerState> stateBuffer = new List<PlayerState>();
        private PlayerState targetState;
        private PlayerState previousState;
        
        // Компоненты
        private GameObject _localPlayer;
        private PlayerControllerRB _playerController;
        private Rigidbody _rigidbody;
        
        // Статистика сети
        private Queue<float> pingHistory = new Queue<float>();
        private Queue<float> jitterHistory = new Queue<float>();
        private float lastPacketTime = 0f;

        private void Start()
        {
            _localPlayer = GameObject.Find("MainPlayer");
            if (_localPlayer == null)
            {
                Debug.LogError("[PlayerSyncHandler] MainPlayer not found!");
                return;
            }
            
            _playerController = _localPlayer.GetComponent<PlayerControllerRB>();
            _rigidbody = _playerController?.GetRigidbody();
            
            if (_playerController == null || _rigidbody == null)
            {
                Debug.LogError("[PlayerSyncHandler] PlayerControllerRB or Rigidbody not found!");
                return;
            }

            // Инициализация начального состояния
            targetState = new PlayerState(
                Time.time,
                _localPlayer.transform.position,
                _localPlayer.transform.rotation,
                Vector3.zero,
                true,
                0f
            );
            previousState = targetState;
        }

        private void Update()
        {
            if (_localPlayer == null || _playerController == null) return;

            UpdateNetworkStatistics();
            InterpolateToTarget();
        }

        private void OnDrawGizmos()
        {
            if (showDebug)
            {
                DrawDebugInfo();
            }
        }

        private void UpdateNetworkStatistics()
        {
            // Обновляем статистику пинга и джиттера
            if (pingHistory.Count > 0)
            {
                float sum = 0f;
                foreach (float ping in pingHistory)
                    sum += ping;
                averagePing = sum / pingHistory.Count;
            }

            if (jitterHistory.Count > 0)
            {
                float sum = 0f;
                foreach (float jitter in jitterHistory)
                    sum += jitter;
                jitterVariance = sum / jitterHistory.Count;
            }

            // Адаптивная задержка интерполяции на основе пинга и джиттера
            interpDelay = Mathf.Clamp(averagePing + jitterVariance * 2f, 0.05f, 0.3f);
        }

        private void InterpolateToTarget()
        {
            float currentTime = Time.time;
            float renderTime = currentTime - interpDelay;

            // Получаем интерполированное состояние
            PlayerState interpolatedState = GetInterpolatedState(renderTime);
            
            // Применяем предсказание если включено
            if (enablePrediction)
            {
                float predictionTime = Mathf.Min(currentTime - interpolatedState.timestamp, maxPredictionTime);
                interpolatedState.position += interpolatedState.velocity * predictionTime;
            }

            // Проверяем нужно ли телепортировать
            float distance = Vector3.Distance(_localPlayer.transform.position, interpolatedState.position);
            if (distance > snapThreshold)
            {
                // Телепортация при большом расхождении
                _localPlayer.transform.position = interpolatedState.position;
                _localPlayer.transform.rotation = interpolatedState.rotation;
                _rigidbody.linearVelocity = interpolatedState.velocity;
                
                if (showDebug)
                    Debug.LogWarning($"[PlayerSync] Teleported player due to large distance: {distance:F2}m");
            }
            else
            {
                // Плавная интерполяция
                _localPlayer.transform.position = Vector3.Lerp(
                    _localPlayer.transform.position,
                    interpolatedState.position,
                    positionLerpRate * Time.deltaTime
                );
                
                _localPlayer.transform.rotation = Quaternion.Slerp(
                    _localPlayer.transform.rotation,
                    interpolatedState.rotation,
                    rotationLerpRate * Time.deltaTime
                );
                
                // Плавное изменение скорости
                _rigidbody.linearVelocity = Vector3.Lerp(
                    _rigidbody.linearVelocity,
                    interpolatedState.velocity,
                    velocityBlendRate * Time.deltaTime
                );
            }

            // Обновляем состояние контроллера
            _playerController.serverIsGrounded = interpolatedState.isGrounded;
            _playerController.serverJumpDelayTime = interpolatedState.jumpDelayTime;
        }

        private PlayerState GetInterpolatedState(float targetTime)
        {
            // Если буфер пустой или время слишком старое, возвращаем текущее состояние
            if (stateBuffer.Count == 0)
                return targetState;

            // Ищем подходящие состояния для интерполяции
            PlayerState from = stateBuffer[0];
            PlayerState to = stateBuffer[0];

            for (int i = 0; i < stateBuffer.Count - 1; i++)
            {
                if (stateBuffer[i].timestamp <= targetTime && targetTime <= stateBuffer[i + 1].timestamp)
                {
                    from = stateBuffer[i];
                    to = stateBuffer[i + 1];
                    break;
                }
            }

            // Если время находится за пределами буфера, используем крайние значения
            if (targetTime < stateBuffer[0].timestamp)
            {
                return stateBuffer[0];
            }
            else if (targetTime > stateBuffer[stateBuffer.Count - 1].timestamp)
            {
                return stateBuffer[stateBuffer.Count - 1];
            }

            // Выполняем интерполяцию между двумя состояниями
            float t = Mathf.Clamp01((targetTime - from.timestamp) / (to.timestamp - from.timestamp));
            
            return new PlayerState(
                targetTime,
                Vector3.Lerp(from.position, to.position, t),
                Quaternion.Slerp(from.rotation, to.rotation, t),
                Vector3.Lerp(from.velocity, to.velocity, t),
                t > 0.5f ? to.isGrounded : from.isGrounded, // Используем ближайшее булевое значение
                Mathf.Lerp(from.jumpDelayTime, to.jumpDelayTime, t)
            );
        }

        private void AddStateToBuffer(PlayerState newState)
        {
            // Добавляем новое состояние в буфер
            stateBuffer.Add(newState);
            
            // Сортируем по времени (на случай если пакеты пришли не по порядку)
            stateBuffer.Sort((a, b) => a.timestamp.CompareTo(b.timestamp));
            
            // Ограничиваем размер буфера
            while (stateBuffer.Count > maxBufferSize)
            {
                stateBuffer.RemoveAt(0);
            }
            
            // Удаляем слишком старые состояния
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

            // Примерный расчет пинга (требует server timestamp)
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
                // Рисуем буферные позиции
                for (int i = 0; i < stateBuffer.Count - 1; i++)
                {
                    Debug.DrawLine(stateBuffer[i].position, stateBuffer[i + 1].position, Color.red, 0.1f);
                }
                
                // Рисуем текущую целевую позицию
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(targetState.position, 0.2f);
            }

            // Логи в консоль
            if (Time.frameCount % 60 == 0) // Каждую секунду
            {
                Debug.Log($"[PlayerSync] Packets: {syncPacketsCount}, Ping: {averagePing:F3}s, " +
                         $"Jitter: {jitterVariance:F3}s, BufferSize: {stateBuffer.Count}, " +
                         $"InterpDelay: {interpDelay:F3}s");
            }
        }

        public PlayerSyncHandler() : base(IncomingPacketType.PlayerSync)
        { }

        public override void OnHandle(IncomingPacketData data)
        {
            IncomingPlayerSyncPacket incomingData = data as IncomingPlayerSyncPacket;
            if (incomingData == null)
            {
                Debug.LogWarning("[PlayerSyncHandler] Received invalid packet data!");
                return;
            }

            float currentTime = Time.time;
            
            // Создаем новое состояние
            PlayerState newState = new PlayerState(
                currentTime, // В идеале здесь должен быть server timestamp
                incomingData.Position,
                incomingData.Rotation,
                incomingData.Velocity,
                incomingData.IsGrounded,
                incomingData.JumpDelayTime
            );

            // Добавляем состояние в буфер для интерполяции
            AddStateToBuffer(newState);
            
            // Обновляем целевое состояние
            previousState = targetState;
            targetState = newState;

            // Обновляем сетевую статистику
            UpdateNetworkPing(currentTime);
            
            syncPacketsCount++;

            if (showDebug && syncPacketsCount % 30 == 0)
            {
                float distance = Vector3.Distance(_localPlayer.transform.position, incomingData.Position);
                Debug.Log($"[PlayerSync] Received packet #{syncPacketsCount}, distance from server: {distance:F3}m");
            }
        }
    }
}