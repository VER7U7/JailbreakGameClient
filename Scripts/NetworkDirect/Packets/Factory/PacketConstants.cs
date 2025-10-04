using System;

namespace NetworkDirect
{
    public enum OutgoingPacketType
    {
        NotUsed = 0,
        NewConnectionPacket,
        ConnectionInvitationCodePacket,
        
        PingPacket = 7, //ping
        ConfirmAsk = 8,
        
        LocalInputSync = 12,
        
        DisconnectPacket = 255,
    }

    public enum IncomingPacketType
    {
        NotUsed = 0,
        ConnectionSendInvitationCodePacket = 1,
        ConnectionSuccessPacket,
        
        PingPacket = 7, //ping
        ConfirmAsk = 8,
        
        AllPlayersInfo = 9,
        AddPlayer = 10,
        DeletePlayer = 11,
        
        PlayerSyncFoot = 12,
        
        ClientSpectator = 13,
        ClientSpawn,
        ClientDeath,
            
        DisconnectPacket = 255,
    }

    public static class IncomingPacketTypeExtensions
    {
        public static bool RequiresConfirmation(this IncomingPacketType packetType)
        {
            switch (packetType)
            {
                case IncomingPacketType.ConnectionSendInvitationCodePacket:
                case IncomingPacketType.ConnectionSuccessPacket:
                case IncomingPacketType.ClientSpectator:
                case IncomingPacketType.ClientSpawn:
                case IncomingPacketType.ClientDeath:
                case IncomingPacketType.AddPlayer:
                case IncomingPacketType.DeletePlayer:
                    return true;
            
                case IncomingPacketType.PingPacket: //ping
                case IncomingPacketType.AllPlayersInfo:
                case IncomingPacketType.DisconnectPacket:
                case IncomingPacketType.ConfirmAsk:
                default: 
                    return false; 
            }
        }
        
        public static IncomingPacketType FromID(int value)
        {
            if (Enum.IsDefined(typeof(IncomingPacketType), value))
            {
                return (IncomingPacketType)value;
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(value), $"No enum constant with value {value}");
            }
        }
    }
    
    public static class OutgoingPacketTypeExtensions
    {
        public static bool RequiresConfirmation(this OutgoingPacketType packetType)
        {
            switch (packetType)
            {
                case OutgoingPacketType.NewConnectionPacket:
                case OutgoingPacketType.ConnectionInvitationCodePacket:
                    return true;
            
                case OutgoingPacketType.PingPacket: //ping
                case OutgoingPacketType.DisconnectPacket:
                case OutgoingPacketType.ConfirmAsk:
                default: 
                    return false; 
            }
        }
        
        public static OutgoingPacketType FromID(int value)
        {
            if (Enum.IsDefined(typeof(OutgoingPacketType), value))
            {
                return (OutgoingPacketType)value;
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(value), $"No enum constant with value {value}");
            }
        }
    }

    public enum DisconnectReason
    {
        VersionNotMatch = 1,
        TryAgain,
        WrongOrder,
        WrongCode,
        TimeOut,
        ClientDisconnect,
        InnerException
    }
}