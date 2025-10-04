using System;
using System.Collections.Generic;
using System.Text;
using CustomUtils;
using DefaultNamespace.NetworkDirect.Gameplay.Entity;
using UnityEngine;

namespace NetworkDirect
{
    public abstract class IncomingPacketData
    {
        public IncomingPacketType Type { get; protected set; }
        public bool ToDispose { get; set; } = true;

        public IncomingPacketData(IncomingPacketType type)
        {
            Type = type;
        }

        public abstract IncomingPacketData Deserialize(byte[] payloadData);

        public void Dispose()
        {
            ToDispose = true;
        }
    }

    public class IncomingConnectionSendInvitationCodePacket : IncomingPacketData
    {
        public int ServerVersion { get; private set; }

        public IncomingConnectionSendInvitationCodePacket() : base(IncomingPacketType.ConnectionSendInvitationCodePacket) { }
        
        public IncomingConnectionSendInvitationCodePacket(int serverVersion) : this() => ServerVersion = serverVersion;

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            ServerVersion = BitConverter.ToInt32(payloadData, 0);
            return this;
        }
    }

    public class IncomingConnectionSuccessPacket : IncomingPacketData
    {
        public short PlayerID { get; private set; }
        public string SuccessText { get; private set; }

        public IncomingConnectionSuccessPacket() : base(IncomingPacketType.ConnectionSuccessPacket){ }

        public IncomingConnectionSuccessPacket(short playerID, string success) : this()
        {
            SuccessText = success;
            PlayerID = playerID;
        }

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            PlayerID = BitConverter.ToInt16(payloadData, 0);
            SuccessText = Encoding.ASCII.GetString(payloadData, 2, payloadData.Length - 2);
            return this;
        }
    }

    public class IncomingPingPacket : IncomingPacketData
    {
        public byte Step { get; private set; }
        public long Timestamp { get; private set; }
        
        public IncomingPingPacket() : base(IncomingPacketType.PingPacket) {}
        
        public IncomingPingPacket(byte step, long timestamp) : this()
        {
            Timestamp = timestamp;
            Step = step;
        }

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            Step = payloadData[0];
            Timestamp = BitConverter.ToInt64(payloadData, 1);
            return this;
        }
    }

    public class IncomingConfirmAskPacket : IncomingPacketData
    {
        public int[] Transfers { get; private set; }
        
        public IncomingConfirmAskPacket() : base(IncomingPacketType.ConfirmAsk) {}

        public IncomingConfirmAskPacket(int[] transfers) : this()
        {
            Transfers = transfers;
        }

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            int countTransfers = payloadData.Length / 4;
            Transfers = new int[countTransfers];
            for (int i = 0; i < countTransfers; i++)
            {
                Transfers[i] = BitConverter.ToInt32(payloadData, i * 4);
            }
            return this;
        }
    }

    public class IncomingDisconnectPacket : IncomingPacketData
    {
        public DisconnectReason Reason { get; private set; }
        
        public IncomingDisconnectPacket() : base(IncomingPacketType.DisconnectPacket) {}
        
        public IncomingDisconnectPacket(DisconnectReason reason) : this() => Reason = reason;

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            Reason = (DisconnectReason)payloadData[0];
            return this;
        }
    }

    public class IncomingPlayerSyncFootPacket : IncomingPacketData
    {
        public int LastReceivedTick { get; private set; }
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Quaternion Rotation { get; private set; }
        public float JumpDelayTime { get; private set; }
        public bool IsGrounded { get; private set; }
        
        public IncomingPlayerSyncFootPacket() : base(IncomingPacketType.PlayerSyncFoot)
        {}

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            NetworkUtils.SemiBinaryReader(payloadData,(br) =>
            {
                LastReceivedTick = br.ReadInt32();
                Position = NetworkUtils.ByteArrayToVector3(br);
                Velocity = NetworkUtils.ByteArrayToVector3(br);
                Rotation = NetworkUtils.ByteArrayToQuaternion(br);
                JumpDelayTime = br.ReadSingle();
                IsGrounded = br.ReadBoolean();
            });
            return this;
        }
    }

    public class IncomingAddPlayerPacket : IncomingPacketData
    {
        public int Count { get; private set; }
        public NetPlayerInfo[] Players { get; private set; } = new NetPlayerInfo[NetworkConstants.SERVER_MAX_PLAYERS];
        
        public IncomingAddPlayerPacket() : base(IncomingPacketType.AddPlayer)
        {}

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            Count = 0;
            
            NetworkUtils.SemiBinaryReader(payloadData, (br) =>
            {
                short playerCount = br.ReadInt16();
                
                if (playerCount <= 0)
                    return;
                
                for (int i = 0; i < playerCount; i++)
                {
                    NetPlayerInfo player = new NetPlayerInfo();
                    
                    player.playerId = br.ReadInt16();
                    player.RTT = br.ReadInt16();
                    player.team = (BasicRules.Team) br.ReadInt16();
                    player.state = (PlayerState) br.ReadInt16();
                    short nicknameLength = br.ReadInt16();
                    player.playerName = Encoding.UTF8.GetString(br.ReadBytes(nicknameLength));
                    player.position = NetworkUtils.ByteArrayToVector3(br);
                    player.rotation = NetworkUtils.ByteArrayToQuaternion(br);

                    Players[i] = player;
                    Count++;
                }
            });
            return this;
        }
    }
    
    public class IncomingDeletePlayerPacket : IncomingPacketData
    {
        public int Count { get; private set; }
        public short[] DeletePlayers { get; private set; } = new short[NetworkConstants.SERVER_MAX_PLAYERS];
        
        public IncomingDeletePlayerPacket() : base(IncomingPacketType.DeletePlayer)
        {}

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            Count = 0;
            
            NetworkUtils.SemiBinaryReader(payloadData, (br) =>
            {
                short playerCount = br.ReadInt16();
                if (playerCount <= 0)
                    return;
                
                for (int i = 0; i < playerCount; i++)
                {
                    DeletePlayers[i] = br.ReadInt16();
                    Count++;
                }
            });
            return this;
        }
    }
    
    public class IncomingAllPlayersInfoPacket : IncomingPacketData
    {
        public int Count { get; private set; }
        public int TickID { get; private set; }
        public NetPlayerInfo[] Players { get; private set; } = new NetPlayerInfo[NetworkConstants.SERVER_MAX_PLAYERS];
        
        public IncomingAllPlayersInfoPacket() : base(IncomingPacketType.AllPlayersInfo)
        {}

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            NetworkUtils.SemiBinaryReader(payloadData, (br) =>
            {
                Count = 0; 
                TickID = br.ReadInt32();
                
                short playerCount = br.ReadInt16();
                if (playerCount <= 0)
                    return;
                
                for (int i = 0; i < playerCount; i++)
                {
                    NetPlayerInfo player = new NetPlayerInfo();
                    player.playerId = br.ReadInt16();
                    player.RTT = br.ReadInt16();
                    player.team = (BasicRules.Team) br.ReadInt16();
                    player.state = (PlayerState) br.ReadInt16();
                    player.position = NetworkUtils.ByteArrayToVector3(br);
                    player.velocity = NetworkUtils.ByteArrayToVector3(br);
                    player.rotation = NetworkUtils.ByteArrayToQuaternion(br);
                    player.cameraPosition = NetworkUtils.ByteArrayToVector3(br);
                    player.cameraRotation = NetworkUtils.ByteArrayToQuaternion(br);
                    
                    Players[i] = player;
                    Count++;
                }
            });
            return this;
        }
    }
}