using System;
using System.Text;
using UnityEngine;

namespace NetworkDirect
{
    public abstract class OutgoingPacketData
    {
        public OutgoingPacketType Type { get; protected set; }

        public OutgoingPacketData(OutgoingPacketType type)
        {
            Type = type;
        }

        public abstract byte[] SerializePayload();
    }

    public class OutgoingNewConnectionPacket : OutgoingPacketData
    {
        public int ClientVersion { get; private set; }

        public OutgoingNewConnectionPacket() : base(OutgoingPacketType.NewConnectionPacket)
        {
        }

        public OutgoingNewConnectionPacket(int version) : this() => ClientVersion = version;

        public override byte[] SerializePayload() => BitConverter.GetBytes(ClientVersion);
    }

    public class OutgoingConnectionInvitationCodePacket : OutgoingPacketData
    {
        public string ClientInvitationCode { get; private set; }

        public OutgoingConnectionInvitationCodePacket() : base(OutgoingPacketType.ConnectionInvitationCodePacket)
        {
        }

        public OutgoingConnectionInvitationCodePacket(string code) : this() => ClientInvitationCode = code;

        public override byte[] SerializePayload() => Encoding.UTF8.GetBytes($"{ClientInvitationCode}");
    }

    public class OutgoingPingPacket : OutgoingPacketData
    {
        public byte Step { get; private set; }
        public long Timestamp { get; private set; }

        public OutgoingPingPacket() : base(OutgoingPacketType.PingPacket)
        {
        }

        public OutgoingPingPacket(byte step, long timestamp) : this()
        {
            Timestamp = timestamp;
            Step = step;
        }

        public override byte[] SerializePayload()
        {
            return NetworkUtils.SemiBinaryWriterOptimized(bw =>
            {
                bw.Write(Step);
                bw.Write(Timestamp);
            });
        }
    }

    public class OutgoingDisconnectPacket : OutgoingPacketData
    {
        public DisconnectReason Reason { get; private set; }

        public OutgoingDisconnectPacket() : base(OutgoingPacketType.DisconnectPacket) { }
        
        public OutgoingDisconnectPacket(DisconnectReason reason) : this() => Reason = reason;

        public override byte[] SerializePayload()
        {
            return new [] { (byte)Reason };
        }
    }

    public class OutgoingConfirmAskPacket : OutgoingPacketData
    {
        public int[] Transfers { get; private set; }
    
        public OutgoingConfirmAskPacket() : base(OutgoingPacketType.ConfirmAsk) {}
        
        public OutgoingConfirmAskPacket(int[] transfer) : this() => Transfers = transfer;

        public override byte[] SerializePayload()
        {
            return NetworkUtils.SemiBinaryWriterOptimized(bw =>
            {
                foreach (int transfer in Transfers)
                {
                    bw.Write(transfer);
                }
            });
        }
    }

    public class OutgoingLocalInputSyncPacket : OutgoingPacketData
    {
        public int Tick { get; private set; }
        //cam
        public Vector3 CameraPosition { get; private set; }
        public Quaternion CameraRotation { get; private set; }
        public float OffsetZ { get; private set; }
        //player
        public float Horizontal { get; private set; }
        public float Vertical { get; private set; }
        public bool JumpDown { get; private set; }
        public bool SprintDown { get; private set; }

        public OutgoingLocalInputSyncPacket () : base(OutgoingPacketType.LocalInputSync) {}

        public OutgoingLocalInputSyncPacket(
            int tick,
            Vector3 camPos = new Vector3(), 
            Quaternion camRot = new Quaternion(),
            float offsetZ = 0f,
            float horizontal = 0f,
            float vertical = 0f,
            bool jumpDown = false,
            bool sprintDown = false) : this()
        { 
            Tick = tick;
            CameraPosition = camPos;
            CameraRotation = camRot;
            OffsetZ = offsetZ;
            Horizontal = horizontal;
            Vertical = vertical;
            JumpDown = jumpDown;
            SprintDown = sprintDown;
        }
        
        public override byte[] SerializePayload()
        {
            return NetworkUtils.SemiBinaryWriterOptimized(bw =>
            {
                bw.Write(Tick);
                bw.Write(NetworkUtils.Vector3ToByteArray(CameraPosition));
                bw.Write(NetworkUtils.QuaternionToByteArray(CameraRotation));
                bw.Write(OffsetZ);
                bw.Write(Horizontal);
                bw.Write(Vertical);
                bw.Write(JumpDown);
                bw.Write(SprintDown);
            });
        }
    }
}