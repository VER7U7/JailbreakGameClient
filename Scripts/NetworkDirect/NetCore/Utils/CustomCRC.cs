namespace NetworkDirect
{
    public class CustomCRC
    {
        private static readonly uint[] _crcTable = new uint[256];

        // Статический конструктор для инициализации таблицы CRC
        static CustomCRC()
        {
            uint poly = 0xEDB88320; // Полином IEEE 802.3
            for (uint i = 0; i < 256; i++)
            {
                uint entry = i;
                for (int j = 0; j < 8; j++)
                {
                    if ((entry & 1) == 1)
                    {
                        entry = (entry >> 1) ^ poly;
                    }
                    else
                    {
                        entry = (entry >> 1);
                    }
                }
                _crcTable[i] = entry;
            }
        }

        /// <summary>
        /// Вычисляет CRC32 хеш для массива байтов.
        /// </summary>
        /// <param name="data">Массив байтов для хеширования.</param>
        /// <returns>CRC32 хеш в виде беззнакового 32-битного целого.</returns>
        public static long GetCrcHash(byte[] data)
        {
            uint crc = 0xFFFFFFFF; // Начальное значение для CRC32

            foreach (byte b in data)
            {
                crc = (crc >> 8) ^ _crcTable[(crc & 0xFF) ^ b];
            }

            return ~crc; // Инвертируем конечный результат и возвращаем как long
        }
    }
}