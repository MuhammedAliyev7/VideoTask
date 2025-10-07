using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

class Program
{
    const int PORT = 11000;
    const int PACKET_SIZE = 1400;

    static void Main()
    {
        UdpClient server = new UdpClient(PORT);
        IPEndPoint clientEP = new IPEndPoint(IPAddress.Any, 0);

        Console.WriteLine("Server hazırdır. Gözlənilir...");

        while (true)
        {
            try
            {
                var data = server.Receive(ref clientEP);
                string msg = System.Text.Encoding.UTF8.GetString(data);
                Console.WriteLine($"Gələn mesaj: {msg} | Ünvan: {clientEP}");

                if (msg == "screenshot")
                {
                    for (int shot = 0; shot < 50; shot++)  
                    {
                        byte[] screenshotBytes = CaptureScreen();

                        int totalLength = screenshotBytes.Length;
                        int packetCount = (totalLength + PACKET_SIZE - 1) / PACKET_SIZE;

                        for (int i = 0; i < packetCount; i++)
                        {
                            int offset = i * PACKET_SIZE;
                            int size = Math.Min(PACKET_SIZE, totalLength - offset);

                            using (MemoryStream ms = new MemoryStream())
                            using (BinaryWriter writer = new BinaryWriter(ms))
                            {
                                writer.Write(packetCount);
                                writer.Write(i);
                                writer.Write(screenshotBytes, offset, size);

                                byte[] packet = ms.ToArray();
                                server.Send(packet, packet.Length, clientEP);
                            }

                             // Kiçik fasilə
                        }

                        Console.WriteLine($"Screenshot {shot + 1}/50 göndərildi.");
                        Thread.Sleep(300); // Növbəti screenshot üçün fasilə
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Server error: " + ex.Message);
            }
        }
    }

    static byte[] CaptureScreen()
    {
        var bounds = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        using Bitmap bmp = new Bitmap(bounds.Width, bounds.Height);
        using Graphics g = Graphics.FromImage(bmp);
        g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);

        using MemoryStream ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
