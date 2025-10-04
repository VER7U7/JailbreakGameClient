using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Threading;
using DefaultNamespace;
using UnityEngine;
using NetworkDirect;
using NetworkDirect.Directors;
using UnityEngine.Serialization;

namespace NetworkDirect
{
    [Serializable]
    public enum ConnectionState
    {
        Disconnected,
        Connecting,
        AwaitingInvitationCode,
        AwaitingConnectionSuccess,
        Connected,
        Error
    }
    
    public class ConnectionManager : MonoBehaviour
    {
        [Header("Dependencies")] 
        public NetworkEngine networkEngine;
        public NetworkDispatcher networkDispatcher;

        [Header("Connection settings")] 
        public short myPlayerID;
        public string myInvitationCode = "JAILBREAK";

        [FormerlySerializedAs("CurrentConnectionState")] public ConnectionState currentConnectionState = ConnectionState.Disconnected;

        public BlockingCollection<NetworkPacket> GamePacketsQueue { get; private set; }

        private Thread processHandshakeThread;
        private CancellationTokenSource cts;
        private volatile bool isRunningHandshake = false;
        public bool isRunning { get; private set; } = false;

        public static event Action OnConnected;
        public static event Action<string> OnConnectionError;
        public static event Action<ConnectionState> OnConnectionStateChanged;

        void Awake()
        {
            Debug.Log("[ConnectionManager] Initialize game version: " + GlobalConstants.GameVersionText);
        }

        void Start()
        {
            if (networkEngine == null || networkDispatcher == null)
            {
                Debug.LogError("Network Engine or Network Dispatcher is null!");
                enabled = false;
                return;
            }

            StartHandshakeProcess();
        }

        void OnDisable()
        {
            if (currentConnectionState != ConnectionState.Disconnected)
                CloseConnection();
        }

        private void OnApplicationQuit()
        {
            if (currentConnectionState != ConnectionState.Disconnected)
                CloseConnection();
        }

        private void SetConnectionState(ConnectionState state, string errorMessage = null)
        {
            currentConnectionState = state;
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                Debug.Log($"[Connetion Manager] Changing state at: {state}");
                OnConnectionStateChanged?.Invoke(state);
                if (state == ConnectionState.Error)
                {
                    OnConnectionError?.Invoke(errorMessage);
                }
                else if (state == ConnectionState.Connected)
                {
                    OnConnected?.Invoke();
                }
            });
        }

        public void StartHandshakeProcess()
        {
            Debug.Log("[Connection Manager] Trying to start connection");//
            
            if (isRunningHandshake) return;

            if (GamePacketsQueue != null && !GamePacketsQueue.IsAddingCompleted)
            {
                GamePacketsQueue.CompleteAdding();
                networkDispatcher.StopProcessing();
            }
            
            GamePacketsQueue = new BlockingCollection<NetworkPacket>();
            networkDispatcher.SetIncomingPacketsQueue(GamePacketsQueue);
            cts = new CancellationTokenSource();

            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                PlayStateDirector.Instance().gameState = GameStateMachine.Connecting;
            });

            networkEngine.InitializeUDP();
            StartCoroutine(DelayedStartHandshake());
        }

        IEnumerator DelayedStartHandshake()
        {
            yield return new WaitForSeconds(1f); 
            SetConnectionState(ConnectionState.Connecting);
            isRunningHandshake = true;
            isRunning = true;
            processHandshakeThread = new Thread(() => ProcessConnectionPackets(cts.Token));
            processHandshakeThread.IsBackground = true;
            processHandshakeThread.Start();

            SendOutgoingPacket(new OutgoingNewConnectionPacket(GlobalConstants.GameVersion));
            Debug.Log("[Connection Manager] Handshake process started");
        }

        private void ProcessConnectionPackets(CancellationToken token)
        {
            try
            {
                while(!token.IsCancellationRequested && networkEngine.IncomingPackets.TryTake(out var receivedNetworkPacket, Timeout.Infinite, token))
                {
                    if (receivedNetworkPacket.PacketID == 0) //received poison packet because 0 id not used in protocol;
                    {
                        SendTimeOutNotification();
                        continue;
                    }
                    if (currentConnectionState == ConnectionState.Connected)
                    {
                        GamePacketsQueue.Add(receivedNetworkPacket);
                    } else if (currentConnectionState == ConnectionState.Error || currentConnectionState == ConnectionState.Disconnected)
                    {
                        Debug.LogWarning("[ConnectionManager] Получен пакет, но соединение в состоянии Error/Disconnected. Игнорируется.");
                    }
                    else
                    {
                        IncomingPacketData parsedPayload = PacketFactory.GetDeserializedPacket((IncomingPacketType)receivedNetworkPacket.PacketID, receivedNetworkPacket.Data);
                        
                        if (parsedPayload == null)
                        {
                            Debug.LogWarning($"[ConnectionManager] Не удалось десериализовать payload входящего пакета рукопожатия (ID: {receivedNetworkPacket.PacketID}).");
                            continue;
                        }

                        // Обрабатываем пакеты рукопожатия
                        HandleIncomingHandshakePacket(parsedPayload);
                    }
                }
            }catch (InvalidOperationException)
            {
                UnityMainThreadDispatcher.Instance().Enqueue(() => Debug.Log("[ConnectionManager] BlockingCollection для рукопожатия завершена."));
            }
            catch(OperationCanceledException) {}
            catch (Exception e)
            {
                SetConnectionState(ConnectionState.Error, $"Ошибка в потоке рукопожатия: {e.Message}");
                Debug.LogError($"[ConnectionManager] Ошибка в потоке рукопожатия: {e.Message}");
            }
            finally
            {
                isRunningHandshake = false;
            }
        }
        
        private void HandleIncomingHandshakePacket(IncomingPacketData parsedPayload)
        {
            switch (currentConnectionState)
            {
                case ConnectionState.Connecting:
                    if (parsedPayload.Type == IncomingPacketType.ConnectionSendInvitationCodePacket)
                    {
                        var invitePacket = parsedPayload as IncomingConnectionSendInvitationCodePacket;
                        Debug.Log(
                            $"[ConnectionManager] Получен IncomingConnectionSendInvitationCodePacket: {invitePacket.ServerVersion}");

                        SendOutgoingPacket(new OutgoingConnectionInvitationCodePacket(myInvitationCode));
                        SetConnectionState(ConnectionState.AwaitingConnectionSuccess);
                    }
                    else
                    {
                        SetConnectionState(ConnectionState.Error, $"Ожидался IncomingConnectionSendInvitationCodePacket, получен {parsedPayload.Type}");
                    }
                    break;

                case ConnectionState.AwaitingConnectionSuccess:
                    if (parsedPayload.Type == IncomingPacketType.ConnectionSuccessPacket)
                    {
                        IncomingConnectionSuccessPacket packet = parsedPayload as IncomingConnectionSuccessPacket;
                        Debug.Log(
                            "[ConnectionManager] Получен IncomingConnectionSuccessPacket. Соединение установлено!");
                        
                        myPlayerID = packet.PlayerID;
                        UnityMainThreadDispatcher.Instance().Enqueue(() =>
                        {
                            PlayStateDirector.Instance().playerId = packet.PlayerID;
                        });
                        
                        SetConnectionState(ConnectionState.Connected);
                        TransferControlToNetworkDispatcher();
                        networkEngine.RTT = 0;
                    }
                    else
                    {
                        SetConnectionState(ConnectionState.Error, $"Ожидался IncomingConnectionSuccessPacket, получен {parsedPayload.Type}");
                    }
                    break;

                case ConnectionState.Connected:
                    Debug.LogWarning(
                        $"[ConnectionManager] Пакет {parsedPayload.Type} получен в состоянии Connected. Это не должно было произойти здесь.");
                    break;

                default:
                    Debug.LogWarning(
                        $"[ConnectionManager] Пакет {parsedPayload.Type} получен в состоянии {currentConnectionState}. Игнорируется.");
                    break;
            }
        }
        
        public void SendOutgoingPacket(OutgoingPacketData outgoingPayload)
        {
            byte[] payloadData = outgoingPayload.SerializePayload();

            NetworkPacket packetToSend = new NetworkPacket(
                payloadData,
                (int)outgoingPayload.Type, // PacketID из enum PacketType
                myPlayerID // PlayerID
            );
            
            networkEngine.SendPacket(packetToSend);
        }
        
        private void TransferControlToNetworkDispatcher()
        {
            if (networkDispatcher != null)
            {
                networkDispatcher.StartProcessing();
            }
            else
            {
                Debug.LogError("[ConnectionManager] NetworkDispatcher не найден для передачи контроля!");
            }
        }
        
        private void StopHandshakeProcess()
        {
            if (!isRunningHandshake) return;

            isRunningHandshake = false;
            cts?.Cancel();
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                PlayStateDirector.Instance().gameState = GameStateMachine.Disconnected;
            });
            if (processHandshakeThread != null && processHandshakeThread.IsAlive)
            {
                if (!processHandshakeThread.Join(5000)) // Ожидаем завершения потока до 5 секунд
                {
                    Debug.LogWarning(
                        "[ConnectionManager] Поток ConnectionManager не завершился вовремя. Попытка прервать.");
                    try { processHandshakeThread.Interrupt(); } catch (Exception) { /* Игнорировать */ }
                }
                processHandshakeThread = null;
                Debug.Log("[ConnectionManager] Поток ConnectionManager завершен.");
            }
        }
        
        public void CloseConnection()
        {
            if (!isRunning)
                return;

            networkEngine?.CloseUDP();
            GamePacketsQueue.CompleteAdding();
            networkDispatcher?.StopProcessing();
            StopHandshakeProcess(); 
            while(GamePacketsQueue.Count > 0)
            {
                NetworkDirect.NetworkPacket p;
                GamePacketsQueue.TryTake(out p);
            }
            isRunning = false;
            SetConnectionState(ConnectionState.Disconnected, "Соединение закрыто");
        }

        public void SendTimeOutNotification()
        {
            if (networkDispatcher == null)
                return;
            
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                try
                {
                    var handler = NetworkHandlersRegistry.Instance().GetRegisteredPacketHandler(IncomingPacketType.DisconnectPacket);
                    handler?.Invoke(new IncomingDisconnectPacket(DisconnectReason.TimeOut));
                }
                catch (Exception e)
                {
                    Debug.LogError(
                        $"[NetworkDispatcher] Dispatcher cant stop correctly because: {e.Message}");
                }
            });
        }
    }
}