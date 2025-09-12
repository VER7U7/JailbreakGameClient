using System;
using System.Text;

namespace NetworkDirect
{
    public class NetworkConstants
    {
        //NEJB -> Network Extended Java Binary Protocol
        
        public static readonly byte[] NEJB_PROTOCOL_HEADER = Encoding.ASCII.GetBytes("NEJB");
        public const int NEJB_PROTOCOL_MAX_LENGTH = 1024;
        public const long NEJB_PLAYER_TIMEOUT_MS = 10_000;
        public const int NEJB_CONFIRM_NOT_LOGIN_MS = 1_000;
        public const int NEJB_CONFIRM_LOGIN_MS = 50;

        public const int SERVER_MAX_PLAYERS = 40;
        public const int SERVER_TICK_RATE = 64;
        public const long NS_PER_SERVER_TICK = 1_000_000_000L / SERVER_TICK_RATE;
    }
    
    
}