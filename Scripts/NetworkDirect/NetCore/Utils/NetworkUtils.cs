using System;
using System.Buffers;
using System.Diagnostics;
using System.IO;
using System.Text;
using Unity.Mathematics;
using UnityEngine;

namespace NetworkDirect
{
    public class NetworkUtils
    {
        
        public static Vector3 Float3ToVector3(float3 arg)
        {
            return new Vector3(arg.x, arg.y, arg.z);
        }

        public static float3 Vector3ToFloat3(UnityEngine.Vector3 arg)
        {
            return new float3(arg.x, arg.y, arg.z);
        }

        public static Quaternion MathQuaternionToUnityQuaternion(quaternion arg)
        {
            return new Quaternion(arg.value.x, arg.value.y, arg.value.z, arg.value.w);
        }

        public static quaternion UnityQuaternionToMathQuaternion(UnityEngine.Quaternion arg)
        {
            return new quaternion(arg.x, arg.y, arg.z, arg.w);
        }
        
        
        public static byte[] Vector3ToByteArray(UnityEngine.Vector3 vector)
        {
            byte[] bytes = new byte[sizeof(float) * 3];
            Buffer.BlockCopy(new float[] { vector.x, vector.y, vector.z }, 0, bytes, 0, bytes.Length);
            return bytes;
        }
        
        public static byte[] QuaternionToByteArray(UnityEngine.Quaternion quaternion)
        {
            byte[] bytes = new byte[sizeof(float) * 4];
            Buffer.BlockCopy(new float[] { quaternion.x, quaternion.y, quaternion.z, quaternion.w }, 0, bytes, 0, bytes.Length);
            return bytes;
        }

        public static UnityEngine.Vector3 ByteArrayToVector3(BinaryReader binaryReader)
        {
            return ByteArrayToVector3(binaryReader.ReadBytes(sizeof(float) * 3));
        }
        
        public static UnityEngine.Quaternion ByteArrayToQuaternion(BinaryReader binaryReader)
        {
            return ByteArrayToQuaternion(binaryReader.ReadBytes(sizeof(float) * 4));
        }

        
        public static UnityEngine.Vector3 ByteArrayToVector3(byte[] bytes)
        {
            if (bytes.Length != sizeof(float) * 3)
                throw new ArgumentException("Invalid byte array length for Vector3.");

            float[] components = new float[3];
            Buffer.BlockCopy(bytes, 0, components, 0, bytes.Length);
            return new UnityEngine.Vector3(components[0], components[1], components[2]);
        }
        
        public static UnityEngine.Quaternion ByteArrayToQuaternion(byte[] bytes)
        {
            if (bytes.Length != sizeof(float) * 4)
                throw new ArgumentException("Invalid byte array length for Vector3.");

            float[] components = new float[4];
            Buffer.BlockCopy(bytes, 0, components, 0, bytes.Length);
            return new UnityEngine.Quaternion(components[0], components[1], components[2], components[3]);
        }

        public static long nanoTime()
        {
            long nano = 10000L * Stopwatch.GetTimestamp();
            nano /= TimeSpan.TicksPerMillisecond;
            nano *= 100L;
            return nano;
        }
        
        public static byte[] SemiBinaryWriterOptimized(Action<BinaryWriter> write, int initialCapacity = 256)
        {
            byte[] buffer = ArrayPool<byte>.Shared.Rent(initialCapacity);

            try
            {
                using (MemoryStream ms = new MemoryStream(buffer))
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    write(bw);

                    byte[] result = new byte[ms.Position];
                    Array.Copy(buffer, 0, result, 0, ms.Position);
                    return result;
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer, clearArray: false);
            }
            
        }

        public static byte[] SemiBinaryWriterOptimizedOptimizedDeplicated(Action<BinaryWriter> write)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    write(bw);
                    return ms.ToArray();
                }
            }
        }
        
        public static void SemiBinaryReader(byte[] data, Action<BinaryReader> read)
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                using (BinaryReader br = new BinaryReader(ms))
                {
                    read(br);
                }
            }
        }
        
        public static void SemiBinaryReaderString(byte[] data, Action<BinaryReader> read)
        {
            using (MemoryStream ms = new MemoryStream(data))
            {
                using (BinaryReader br = new BinaryReader(ms, Encoding.UTF8))
                {
                    read(br);
                }
            }
        }
    }
    
    public static class FastTime
    {
        private static readonly long baseUnixMs;
        private static readonly Stopwatch sw = Stopwatch.StartNew();

        static FastTime()
        {
            baseUnixMs = (long)(DateTime.UtcNow - new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalMilliseconds;
        }

        public static long Milliseconds()
        {
            return baseUnixMs + sw.ElapsedMilliseconds;
        }
    }
}