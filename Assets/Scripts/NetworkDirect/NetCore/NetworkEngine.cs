using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading;
using NetworkDirect;
using UnityEngine;
using Random = System.Random;

public class NetworkEngine : MonoBehaviour
{
    public string serverIP = "127.0.0.1";
    public int serverPort = 5000;
    public int clientPort = 0;

    private UdpClient _udpClient;
    private Thread _receiveThread;
    private Thread _processWaitingPacketsThread;
    private bool isRunning = false;
    private Random _random = new Random();
    private static NetworkEngine _instance;

    [Header("Runtime Information")]
    public volatile int RTT;
    public long _pingSentTime { private get; set; }
    public long _lastReceivedTime { get; private set; }
    public int receivedConfirmPackets;
    public int sentConfirmPackets;
    public int lossPackets;

    public BlockingCollection<NetworkPacket> IncomingPackets { get; private set; }
    private ConcurrentDictionary<int, NetworkPacket> _waitingConfirmPackets;
    private ConcurrentQueue<int> _confirmedPacketsQueue;
    private long _firstConfirmPacketTime;
    
    void Awake()
    {
        InitializeUDP();
    }

    void OnDisable()
    {
        CloseUDP();
    }

    void OnApplicationQuit()
    {
        CloseUDP();
    }
    
    public static NetworkEngine Instance()
    {
        if (_instance == null)
        {
            _instance = FindFirstObjectByType<NetworkEngine>();
            //if instance still equals null - game scene not loaded or in critical error
        } 
        return _instance;
    }

    public void InitializeUDP()
    {
        if (isRunning) return;

        try
        {
            RTT = 2000;
            _lastReceivedTime = FastTime.Milliseconds();
            
            IncomingPackets = new BlockingCollection<NetworkPacket>();
            _waitingConfirmPackets = new ConcurrentDictionary<int, NetworkPacket>();
            _confirmedPacketsQueue = new ConcurrentQueue<int>();
            isRunning = true;
            _receiveThread = new Thread(new ThreadStart(ReceiveData));
            _receiveThread.IsBackground = true;
            _receiveThread.Start();
            
            _processWaitingPacketsThread = new Thread(new ThreadStart(ProcessWaitingConfirmPackets));
            _processWaitingPacketsThread.IsBackground = true;
            _processWaitingPacketsThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogError($"Error by initialization: {e.Message}");
            CloseUDP();
        }
    }
    
    public void ReceiveData()
    {
        _udpClient = new UdpClient(clientPort);
        _udpClient.Connect(serverIP, serverPort);
        Debug.Log($"UDP client was initialized. Sending UDP data to {serverIP}:{serverPort}, receiving data on port {((IPEndPoint)_udpClient.Client.LocalEndPoint).Port} ");
        
        
        while (isRunning)
        {
            try
            {
                IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = _udpClient.Receive(ref remoteEndPoint);

                /*string debug = "";
                foreach (byte b in data)
                {
                    debug += (int)b + " ";
                }
                Debug.Log(debug + " " + data.Length);*/
                
                NetworkPacket packet = ParsePacket(data);
                if (packet.PacketID == (int)IncomingPacketType.NotUsed)
                    continue;
                
                if (UpdateWaitingConfirmPackets(packet))
                    continue;
                ProcessRTT(packet);
                IncomingPackets.Add(packet);
                _lastReceivedTime = FastTime.Milliseconds();
            }
            catch (SocketException e)
            {
                if (isRunning)
                {
                    Debug.LogWarning($"SocketException by receive data: {e.Message}");
                }
            }
            catch (InvalidDataException e)
            {
                Debug.LogWarning($"InvalidDataException by receive data {e.Message}");
            }
            catch (Exception e)
            {
                if (isRunning)
                {
                    Debug.LogError($"Error by receive data: {e.Message}");
                }
            }
        }
    }

    public bool UpdateWaitingConfirmPackets(NetworkPacket packet)
    {
        if (packet.PacketID == (short)IncomingPacketType.ConfirmAsk)
        {
            IncomingConfirmAskPacket incomingPacket = new IncomingConfirmAskPacket().Deserialize(packet.Data) as IncomingConfirmAskPacket;
            if (incomingPacket == null)
                return true;
            
            foreach (int transfer in incomingPacket.Transfers)
            {
                bool hasRemoved = _waitingConfirmPackets.TryRemove(transfer, out NetworkPacket packetValue);
                if (hasRemoved)
                {
                    receivedConfirmPackets++;
                }
            }
            return true;
        }
        else
        {
            IncomingPacketType incomingPacketType = IncomingPacketTypeExtensions.FromID(packet.PacketID);
            if (incomingPacketType.RequiresConfirmation())
            {
                if (_confirmedPacketsQueue.Count < 1)
                {
                    _firstConfirmPacketTime = FastTime.Milliseconds();
                    _confirmedPacketsQueue.Enqueue(packet.PacketTransferID);
                }
                else
                {
                    _confirmedPacketsQueue.Enqueue(packet.PacketTransferID);
                }
            }
        }
        return false;
    }

    public void ProcessWaitingConfirmPackets()
    {
        while (isRunning)
        {
            long currentTime = FastTime.Milliseconds();
            foreach (KeyValuePair<int, NetworkPacket> packet in _waitingConfirmPackets)
            {
                int preRTT = RTT + 8;
                if (preRTT > NetworkConstants.NEJB_PLAYER_TIMEOUT_MS)
                    preRTT = NetworkConstants.NEJB_CONFIRM_NOT_LOGIN_MS;

                int confirmDelay = Math.Max(RTT * 2, NetworkConstants.NEJB_CONFIRM_LOGIN_MS);
                if ((currentTime - packet.Value.Timestamp) > confirmDelay)
                {
                    packet.Value.Timestamp = currentTime;
                    SendBytes(packet.Value.GetFormattedData());
                    lossPackets++;
                }
            }

            if (
                    (currentTime - _firstConfirmPacketTime > 10 &&
                    _confirmedPacketsQueue.Count > 0) || 
                    _confirmedPacketsQueue.Count >= 5)
            {
                OutgoingConfirmAskPacket outgoingConfirmAskPacket = new OutgoingConfirmAskPacket(new int[_confirmedPacketsQueue.Count]);
                for (int i = 0; i < outgoingConfirmAskPacket.Transfers.Length; i++)
                {
                    _confirmedPacketsQueue.TryDequeue(out int transfer);
                    outgoingConfirmAskPacket.Transfers[i] = transfer;
                }
                _firstConfirmPacketTime = FastTime.Milliseconds();
                SendPacket(new NetworkPacket(outgoingConfirmAskPacket.SerializePayload(), (int)OutgoingPacketType.ConfirmAsk));
                sentConfirmPackets += outgoingConfirmAskPacket.Transfers.Length;
            }

            if (currentTime - _lastReceivedTime > NetworkConstants.NEJB_PLAYER_TIMEOUT_MS)
            {
                IncomingPackets.Add(new NetworkPacket(new byte[]{}, 0)); // poison packet
                _lastReceivedTime = FastTime.Milliseconds();
            }
            Thread.Sleep(1);
        }
    }
    
    private void ProcessRTT(NetworkPacket packet)
    {
        if (packet.PacketID == (short)IncomingPacketType.PingPacket)
        {
            IncomingPingPacket ask = PacketFactory.GetDeserializedPacket(IncomingPacketType.PingPacket, packet.Data) as IncomingPingPacket;
            long currentTime = FastTime.Milliseconds();
            OutgoingPingPacket outAsk = new OutgoingPingPacket((byte)(ask.Step + 1), FastTime.Milliseconds());
            NetworkPacket networkPacket = new NetworkPacket(outAsk.SerializePayload(), (int)outAsk.Type);
            SendPacket(networkPacket);
            int newRTT = (int)(currentTime - _pingSentTime);
            if (RTT == 0)
                RTT = newRTT;
            else
                RTT = (RTT * 9 + newRTT) / 10;
            Debug.Log($"Ping: {RTT}ms");
            PacketFactory.Release(ask);
        }
    }

    public NetworkPacket ParsePacket(byte[] data)
    {
        using (MemoryStream ms = new MemoryStream(data))
        {
            using (BinaryReader br = new BinaryReader(ms))
            {
                byte[] headerBuffer = br.ReadBytes(4);
                if (headerBuffer.SequenceEqual(NetworkConstants.NEJB_PROTOCOL_HEADER))
                {
                    short dataLength = br.ReadInt16();
                    short packetID = br.ReadInt16();
                    int packetTransferID = br.ReadInt32();
                    long timestamp = br.ReadInt64();
                    byte[] dataBuffer = br.ReadBytes(dataLength);
                    long commitHash = br.ReadInt64();
                    NetworkPacket incomingPacket = new NetworkPacket(dataBuffer, packetID, packetTransferID, timestamp, commitHash);
                    if (incomingPacket.ConfirmHashCode == incomingPacket.GetCRCHash(dataBuffer))
                    {
                        return incomingPacket;
                    }
                    else
                    {
                        throw new InvalidDataException("CRC Hashes didnt match.");
                    }
                }
                else
                {
                    throw new InvalidDataException("Invalid packet header");
                }
            }
        }
    }

    public void SendPacket(NetworkPacket packet)
    {
        OutgoingPacketType outgoingPacketType = OutgoingPacketTypeExtensions.FromID(packet.PacketID);
        if (outgoingPacketType.RequiresConfirmation())
        {
            int transferID = 1;
            while (_waitingConfirmPackets.ContainsKey(transferID))
            {
                transferID = _random.Next(Int32.MaxValue);
            }
            
            packet.PacketTransferID = transferID;
            _waitingConfirmPackets.TryAdd(transferID, packet);
        }
        SendBytes(packet.GetFormattedData());
    }
    
    private void SendBytes(byte[] data)
    {
        if (!isRunning || _udpClient == null)
        {
            Debug.LogWarning("UDP client not initialized");
        }

        try
        {
            _udpClient.Send(data, data.Length);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error by sending data: {e.Message}");
        }
    }

    public void CloseUDP()
    {
        if (!isRunning) return;

        OutgoingDisconnectPacket disconnectPacket = new OutgoingDisconnectPacket(DisconnectReason.ClientDisconnect);
        SendPacket(new NetworkPacket(disconnectPacket.SerializePayload(), (int)disconnectPacket.Type));
        
        isRunning = false;
        try
        {
            if (_processWaitingPacketsThread != null && _processWaitingPacketsThread.IsAlive)
            {
                _waitingConfirmPackets.Clear();
                _processWaitingPacketsThread.Join();
                _processWaitingPacketsThread = null;
                Debug.Log("Update waiting packets thread closed.");
            }
            
            if (_udpClient != null)
            {
                _udpClient.Close();
                _udpClient = null;
                Debug.Log("UDP client closed.");
            }
            
            IncomingPackets.CompleteAdding();

            if (_receiveThread != null && _receiveThread.IsAlive)
            {
                _receiveThread.Join();
                _receiveThread = null;
                Debug.Log("Receive thread closed.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error by closing UDP: {e.Message}");
        }
    }

}
