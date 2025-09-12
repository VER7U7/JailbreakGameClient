using System;
using System.IO;
using System.Text;
using System.Transactions;


namespace NetworkDirect
{
    
    public class NetworkPacket
    {
        public short PacketID { get; set; }
        public int PacketTransferID { get; set; }
        public long Timestamp { get; set; }

        /// <summary>
        /// Hash code calculated by server. If u want receive hash code of packet, call GetCRCHash funciton.
        /// </summary>
        public long ConfirmHashCode { get; set; }

        public byte[] Data { get; set; }

        public NetworkPacket(byte[] data, int packetID, int packetTransferID, long timestamp, long confirmHashCode)
        {
            this.Data = data;
            this.PacketID = (short)packetID;
            this.PacketTransferID = packetTransferID;
            this.Timestamp = timestamp;
            this.ConfirmHashCode = confirmHashCode;
        }

        public NetworkPacket(byte[] data, int packetID, int packetTransferID) : this(data,  packetID, packetTransferID,  DateTimeOffset.Now.ToUnixTimeMilliseconds(),  0)
        {
            ConfirmHashCode = GetCRCHash(data);
        }

        public NetworkPacket(byte[] data, int packetID) : this(data,  packetID, 0,  DateTimeOffset.Now.ToUnixTimeMilliseconds(),  0)
        {
            ConfirmHashCode = GetCRCHash(data);
        }

        public byte[] GetFormattedData()
        {
            return NetworkUtils.SemiBinaryWriter(bw =>
            {
                bw.Write(NetworkConstants.NEJB_PROTOCOL_HEADER);
                bw.Write((short)Data.Length);
                bw.Write(PacketID);
                bw.Write(PacketTransferID);
                bw.Write(Timestamp);
                bw.Write(Data);
                bw.Write(GetCRCHash(Data));
            });
        }
        
        public long GetCRCHash(byte[] data)
        {
            CustomCRC crc = new CustomCRC();
            return crc.GetCrcHash(data);
        }
    }
}