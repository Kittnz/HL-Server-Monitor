using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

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
        private const int TIMEOUT_MS = 2000;

        public static ServerQueryResult QueryServer(string ipAddress, int port)
        {
            var result = new ServerQueryResult { Success = false };

            try
            {
                using var client = new UdpClient();
                client.Client.SendTimeout = TIMEOUT_MS;
                client.Client.ReceiveTimeout = TIMEOUT_MS;

                var endpoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
                
                // A2S_INFO query for Source/GoldSrc servers
                // Header: FF FF FF FF 54
                // String: "Source Engine Query\0"
                byte[] query = new byte[] { 
                    0xFF, 0xFF, 0xFF, 0xFF, 0x54, 
                    0x53, 0x6F, 0x75, 0x72, 0x63, 0x65, 0x20, 0x45, 0x6E, 0x67, 0x69, 0x6E, 0x65, 0x20, 0x51, 0x75, 0x65, 0x72, 0x79, 0x00 
                };

                client.Send(query, query.Length, endpoint);

                IPEndPoint remoteEndpoint = null;
                byte[] response = client.Receive(ref remoteEndpoint);

                if (response.Length > 5)
                {
                    // Check for challenge response (0x41)
                    if (response[4] == 0x41)
                    {
                        // Send query with challenge
                        byte[] challengeQuery = new byte[query.Length + 4];
                        Array.Copy(query, challengeQuery, query.Length);
                        Array.Copy(response, 5, challengeQuery, query.Length, 4);
                        
                        client.Send(challengeQuery, challengeQuery.Length, endpoint);
                        response = client.Receive(ref remoteEndpoint);
                    }

                    // Parse A2S_INFO response (0x49 for Source, 0x6D for old GoldSrc)
                    if (response.Length > 5 && (response[4] == 0x49 || response[4] == 0x6D))
                    {
                        result.Success = true;
                        int index = 5;

                        // Skip protocol version (1 byte)
                        index++;

                        // Read server name (null-terminated string)
                        result.ServerName = ReadNullTerminatedString(response, ref index);

                        // Read map name (null-terminated string)
                        result.Map = ReadNullTerminatedString(response, ref index);

                        // Skip game directory and game description
                        ReadNullTerminatedString(response, ref index); // folder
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
                    }
                }
            }
            catch (SocketException)
            {
                result.Success = false;
            }
            catch (Exception)
            {
                result.Success = false;
            }

            return result;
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
