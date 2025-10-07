using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace UdpScreenshotClient
{
    public partial class MainWindow : Window
    {
        const int PORT = 11000;
        const int PACKET_SIZE = 1400;

        UdpClient client;
        IPEndPoint serverEP;

        int expectedPackets = 0;
        Dictionary<int, byte[]> receivedPackets = new Dictionary<int, byte[]>();

        public MainWindow()
        {
            InitializeComponent();

            client = new UdpClient(0);
            // Burada serverin IP-ni özünə uyğun dəyiş
            serverEP = new IPEndPoint(IPAddress.Parse("127.0.0.1"), PORT);

            Task.Run(() => ReceivePacketsAsync());
        }

        private async void btnRequest_Click(object sender, RoutedEventArgs e)
        {
            lock (receivedPackets)
            {
                receivedPackets.Clear();
                expectedPackets = 0;
            }

            byte[] requestData = System.Text.Encoding.UTF8.GetBytes("screenshot");
            await client.SendAsync(requestData, requestData.Length, serverEP);
        }

        private async Task ReceivePacketsAsync()
        {
            while (true)
            {
                try
                {
                    var result = await client.ReceiveAsync();

                    using MemoryStream ms = new MemoryStream(result.Buffer);
                    using BinaryReader reader = new BinaryReader(ms);

                    int packetCount = reader.ReadInt32();
                    int packetIndex = reader.ReadInt32();
                    int dataLength = (int)(ms.Length - ms.Position);

                    byte[] data = reader.ReadBytes(dataLength);

                    lock (receivedPackets)
                    {
                        if (expectedPackets == 0)
                            expectedPackets = packetCount;

                        if (!receivedPackets.ContainsKey(packetIndex))
                            receivedPackets[packetIndex] = data;

                        if (receivedPackets.Count == expectedPackets)
                        {
                            byte[] fullData = CombinePackets(receivedPackets, expectedPackets);

                            Dispatcher.Invoke(() => ShowImage(fullData));

                            receivedPackets.Clear();
                            expectedPackets = 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Client error: " + ex.Message);
                }
            }
        }

        private byte[] CombinePackets(Dictionary<int, byte[]> packets, int count)
        {
            using MemoryStream ms = new MemoryStream();
            for (int i = 0; i < count; i++)
            {
                ms.Write(packets[i], 0, packets[i].Length);
            }
            return ms.ToArray();
        }

        private void ShowImage(byte[] imageData)
        {
            try
            {
                BitmapImage bmp = new BitmapImage();
                using MemoryStream ms = new MemoryStream(imageData);
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;
                bmp.EndInit();
                imgScreenshot.Source = bmp;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Şəkil göstərilərkən xəta: " + ex.Message);
            }
        }
    }
}
