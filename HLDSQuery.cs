using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace HLServerMonitor
{
    public class ServerQueryResult
    {
        public bool Success { get; set; }
        public string ServerName { get; set; } = "";
        public string Map { get; set; } = "";
        public int Players { get; set; }
        public int MaxPlayers { get; set; }
    }

    public class HLDSQuery
    {
        private const int TIMEOUT_MS = 2000;  // Increased to 2 seconds
        private const int MAX_RETRIES = 1;

        public static ServerQueryResult QueryServer(string ipAddress, int port)
        {
            var result = new ServerQueryResult { Success = false };

            // Try old HL1 protocols first for CS 1.5
            for (int retry = 0; retry < MAX_RETRIES; retry++)
            {
                // Try old GoldSrc query format first (simpler, faster)
                if (TryQueryGoldSrc(ipAddress, port, out result))
                    break;

                // If that fails, try newer Source Engine query
                if (TryQuerySource(ipAddress, port, out result))
                    break;
            }

            // If still failed and port is standard game port, try common alternatives
            if (!result.Success && port >= 27015 && port <= 27050)
            {
                // Try port + 1 (common query port offset)
                System.Diagnostics.Debug.WriteLine($"Trying alternate query port {port + 1}");
                if (TryQueryGoldSrc(ipAddress, port + 1, out result))
                    return result;
                if (TryQuerySource(ipAddress, port + 1, out result))
                    return result;
                
                // For very old HLDS (CS 1.5), sometimes they use port - 5
                if (port > 27010)
                {
                    System.Diagnostics.Debug.WriteLine($"Trying legacy query port {port - 5}");
                    if (TryQueryGoldSrc(ipAddress, port - 5, out result))
                        return result;
                }
            }

            return result;
        }

        public static async Task<ServerQueryResult> QueryServerAsync(string ipAddress, int port)
        {
            return await Task.Run(() => QueryServer(ipAddress, port));
        }

        private static bool TryQueryGoldSrc(string ipAddress, int port, out ServerQueryResult result)
        {
            result = new ServerQueryResult { Success = false };

            try
            {
                using var client = new UdpClient();
                client.Client.SendTimeout = TIMEOUT_MS;
                client.Client.ReceiveTimeout = TIMEOUT_MS;

                var endpoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
                client.Connect(endpoint);

                // Try old Half-Life 1 query first (details request)
                byte[] detailsQuery = new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x64, 0x65, 0x74, 0x61, 0x69, 0x6C, 0x73, 0x00 };
                client.Send(detailsQuery, detailsQuery.Length);

                IPEndPoint remoteEndpoint = new IPEndPoint(IPAddress.Any, 0);
                byte[] response = null;
                
                try
                {
                    response = client.Receive(ref remoteEndpoint);
                    if (ParseDetailsResponse(response, result))
                        return true;
                }
                catch
                {
                    // If details query fails, try the standard info query
                }

                // Old GoldSrc info query - just the header
                byte[] query = new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x54 };
                client.Send(query, query.Length);
                response = client.Receive(ref remoteEndpoint);

                return ParseResponse(response, result);
            }
            catch
            {
                return false;
            }
        }

        private static bool TryQuerySource(string ipAddress, int port, out ServerQueryResult result)
        {
            result = new ServerQueryResult { Success = false };

            try
            {
                using var client = new UdpClient();
                client.Client.SendTimeout = TIMEOUT_MS;
                client.Client.ReceiveTimeout = TIMEOUT_MS;

                var endpoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
                client.Connect(endpoint);

                // A2S_INFO query for Source servers
                byte[] query = new byte[] { 
                    0xFF, 0xFF, 0xFF, 0xFF, 0x54, 
                    0x53, 0x6F, 0x75, 0x72, 0x63, 0x65, 0x20, 0x45, 0x6E, 0x67, 0x69, 0x6E, 0x65, 0x20, 0x51, 0x75, 0x65, 0x72, 0x79, 0x00 
                };

                client.Send(query, query.Length);

                IPEndPoint remoteEndpoint = new IPEndPoint(IPAddress.Any, 0);
                byte[] response = client.Receive(ref remoteEndpoint);

                // Check for challenge response (0x41)
                if (response.Length > 5 && response[4] == 0x41)
                {
                    // Send query with challenge
                    byte[] challengeQuery = new byte[query.Length + 4];
                    Array.Copy(query, challengeQuery, query.Length);
                    Array.Copy(response, 5, challengeQuery, query.Length, 4);
                    
                    client.Send(challengeQuery, challengeQuery.Length);
                    response = client.Receive(ref remoteEndpoint);
                }

                return ParseResponse(response, result);
            }
            catch
            {
                return false;
            }
        }

        private static bool ParseResponse(byte[] response, ServerQueryResult result)
        {
            try
            {
                if (response.Length <= 5)
                    return false;

                // Parse A2S_INFO response (0x49 for Source, 0x6D for old GoldSrc)
                if (response[4] != 0x49 && response[4] != 0x6D)
                    return false;

                result.Success = true;
                int index = 5;

                // Skip protocol version (1 byte)
                if (index < response.Length)
                    index++;

                // Read server name (null-terminated string)
                if (index < response.Length)
                    result.ServerName = ReadNullTerminatedString(response, ref index);

                // Read map name (null-terminated string)
                if (index < response.Length)
                    result.Map = ReadNullTerminatedString(response, ref index);

                // Skip game directory and game description
                if (index < response.Length)
                    ReadNullTerminatedString(response, ref index); // folder
                if (index < response.Length)
                    ReadNullTerminatedString(response, ref index); // game

                // Skip AppID for Source servers
                if (response[4] == 0x49 && index + 2 <= response.Length)
                {
                    index += 2;
                }

                // Read player count and max players
                if (index + 1 < response.Length)
                {
                    result.Players = response[index++];
                    result.MaxPlayers = response[index++];
                }

                return true;
            }
            catch
            {
                result.Success = false;
                return false;
            }
        }

        private static bool ParseDetailsResponse(byte[] response, ServerQueryResult result)
        {
            try
            {
                if (response.Length <= 5)
                    return false;

                // Old HL1 details response starts with FF FF FF FF 6D
                if (response[4] != 0x6D)
                    return false;

                result.Success = true;
                int index = 5;

                // Read IP address (null-terminated string) - we skip this
                if (index < response.Length)
                    ReadNullTerminatedString(response, ref index);

                // Read server name (null-terminated string)
                if (index < response.Length)
                    result.ServerName = ReadNullTerminatedString(response, ref index);

                // Read map name (null-terminated string)
                if (index < response.Length)
                    result.Map = ReadNullTerminatedString(response, ref index);

                // Skip game directory (null-terminated string)
                if (index < response.Length)
                    ReadNullTerminatedString(response, ref index);

                // Skip game description (null-terminated string)
                if (index < response.Length)
                    ReadNullTerminatedString(response, ref index);

                // Read player count (1 byte)
                if (index < response.Length)
                    result.Players = response[index++];

                // Read max players (1 byte)
                if (index < response.Length)
                    result.MaxPlayers = response[index++];

                return true;
            }
            catch
            {
                result.Success = false;
                return false;
            }
        }

        private static string ReadNullTerminatedString(byte[] data, ref int index)
        {
            int start = index;
            while (index < data.Length && data[index] != 0)
                index++;
            
            string result = Encoding.UTF8.GetString(data, start, index - start);
            index++; // Skip null terminator
            return result;
        }
    }
}
