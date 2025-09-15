using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Collections.Concurrent;
using System.Text;

namespace NetworkDirect
{
    public class NetworkDispatcher : MonoBehaviour
    {
        private BlockingCollection<NetworkPacket> _incomingGamePacketsQueue;

        private Thread processThread;
        private volatile bool isProcessing;
        private CancellationTokenSource cts;

        private static Dictionary<IncomingPacketType, Action<IncomingPacketData>> packetHandlers = new Dictionary<IncomingPacketType, Action<IncomingPacketData>>();
        
        public void SetIncomingPacketsQueue(BlockingCollection<NetworkPacket> incomingGamePacketsQueue)
        {
            _incomingGamePacketsQueue = incomingGamePacketsQueue;
        }

        public void StartProcessing()
        {
            if (isProcessing) return;
            if (_incomingGamePacketsQueue == null)
            {
                Debug.LogError("[NetworkDispatcher] Incoming game packets queue is null");
                return;
            }

            cts = new CancellationTokenSource();
            isProcessing = true;
            processThread = new Thread(() => ProcessGamePackets(cts.Token));
            processThread.IsBackground = true;
            processThread.Start();
            Debug.Log("[NetworkDispatcher] thread processing game packets is started.");
        }
        
        void OnDisable()
        {
            StopProcessing();
        }

        void OnApplicationQuit()
        {
            StopProcessing();
        }
        
        public static void RegisterPacketHandler(IncomingPacketType packetHandlerType, Action<IncomingPacketData> handler)
        {
            packetHandlers.Add(packetHandlerType, handler);
        }

        public static Action<IncomingPacketData> GetRegisteredPacketHandler(IncomingPacketType packetHandlerType)
        {
            packetHandlers.TryGetValue(packetHandlerType, out Action<IncomingPacketData> handler);
            return handler;
        }

        private void ProcessGamePackets(CancellationToken token)
        {
            try
            {
                //                foreach (var receivedNetworkPacket in _incomingGamePacketsQueue.GetConsumingEnumerable())
                while (!token.IsCancellationRequested &&
                       _incomingGamePacketsQueue.TryTake(out var receivedNetworkPacket, Timeout.Infinite, token))
                {
                    IncomingPacketData parsedPayload =
                        PacketFactory.GetDeserializedPacket((IncomingPacketType)receivedNetworkPacket.PacketID,
                            receivedNetworkPacket.Data);

                    if (parsedPayload == null)
                    {
                        Debug.LogWarning(
                            $"[NetworkDispatcher] Не удалось десериализовать payload игрового пакета (ID: {receivedNetworkPacket.PacketID}).");
                        continue;
                    }

                    if (packetHandlers.TryGetValue(parsedPayload.Type, out var handler))
                    {
                        UnityMainThreadDispatcher.Instance().Enqueue(() =>
                        {
                            try
                            {
                                handler?.Invoke(parsedPayload);
                            }
                            catch (Exception e)
                            {
                                Debug.LogError(
                                    $"[NetworkDispatcher] Ошибка в обработчике игрового пакета типа {parsedPayload.Type}: {e.Message};");
                                Debug.LogException(e);
                            }

                            parsedPayload.Dispose();
                        });
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[NetworkDispatcher] Нет обработчика для игрового пакета типа: {parsedPayload.Type}. Payload Data: {Encoding.UTF8.GetString(receivedNetworkPacket.Data)}");
                    }
                }

                Debug.Log("[NetworkDispatcher] Очередь игровых пакетов завершена, поток обработки остановлен.");
            }
            catch (InvalidOperationException)
            {
                Debug.Log("[NetworkDispatcher] Очередь игровых пакетов завершена (InvalidOperationException).");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[NetworkDispatcher] Thread was cancelled.");
            }
            catch (Exception e)
            {
                Debug.LogError(
                    $"[NetworkDispatcher] Критическая ошибка в потоке обработки игровых пакетов: {e.Message}");
                Debug.LogException(e);
            }
            finally
            {
                isProcessing = false;
            }
        }
        
        public void StopProcessing()
        {
            if (!isProcessing) return;
            
            cts?.Cancel();
            
            isProcessing = false;
            if (_incomingGamePacketsQueue != null && !_incomingGamePacketsQueue.IsAddingCompleted)
            {
                _incomingGamePacketsQueue.CompleteAdding();
            }
            
            if (processThread != null && processThread.IsAlive)
            {
                if (!processThread.Join(5000)) // Ожидаем завершения потока до 5 секунд
                {
                    Debug.LogWarning("[NetworkDispatcher] Поток не завершился вовремя. Попытка прервать.");
                    try { processThread.Interrupt(); } catch (Exception) { /* Игнорировать */ }
                }
                processThread = null;
                Debug.Log("[NetworkDispatcher] Поток обработки игровых пакетов завершен.");
            }
        }
        
    }
}