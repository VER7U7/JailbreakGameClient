using System;
using UnityEngine;

namespace NetworkDirect
{
    public class IncomingSpectatorPacket : IncomingPacketData
    {
        public int AnimationID { get; private set; }

        public IncomingSpectatorPacket() : base(IncomingPacketType.ClientSpectator) {}
        public IncomingSpectatorPacket(int animationID) : this() => AnimationID = animationID;

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            this.AnimationID = BitConverter.ToInt32(payloadData, 0);
            return this;
        }
    }

    public class IncomingSpawnPacket : IncomingPacketData
    {
        public short TeamID { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        
        public IncomingSpawnPacket() : base(IncomingPacketType.ClientSpawn) {}

        public IncomingSpawnPacket(short teamID, Vector3 position, Quaternion rotation) : this()
        {
            this.TeamID = teamID;
            this.Position = position;
            this.Rotation = rotation;
        }

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            NetworkUtils.SemiBinaryReader(payloadData, br =>
            {
                TeamID = br.ReadInt16();
                Position = NetworkUtils.ByteArrayToVector3(br);
                Rotation = NetworkUtils.ByteArrayToQuaternion(br);
            });
            return this;
        }
    }

    public class IncomingDeathPacket : IncomingPacketData
    {
        public short DeathReason { get; private set; }

        public IncomingDeathPacket() : base(IncomingPacketType.ClientDeath)
        {}
        public IncomingDeathPacket(short deathReason) : this() => DeathReason = deathReason;

        public override IncomingPacketData Deserialize(byte[] payloadData)
        {
            DeathReason = BitConverter.ToInt16(payloadData, 0);
            return this;
        }
    }
}