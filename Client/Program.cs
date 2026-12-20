using System;
using System.Formats.Asn1;
using System.Net.Sockets;
using System.Text;

namespace Client;

class Program
{
    static string name = "";
    static async Task Main()
    {
        // connect to server
        string server = "192.168.0.161";
        int port = 45445;
        
        var client = new TcpClient(server, port);
        var stream = client.GetStream();

        // client is writing name
        var bufferOk = new byte[1];
        while(bufferOk[0] == 0)
        {
            Console.Write("Enter your name: ");
            name = Console.ReadLine();
            name = name.Trim();
            if(name != "")
            {
                var nameByte = Encoding.UTF8.GetBytes(name);
                stream.Write(nameByte, 0, nameByte.Length); 
                var bytesRead = stream.Read(bufferOk, 0, bufferOk.Length);
                if(bufferOk[0] == 0) Console.WriteLine("That name is taken.");
            }
        }

        Console.WriteLine($"Your name is {name}.");

        Console.WriteLine("Connect to server.");

        await Task.WhenAny(GiveMessage(stream), SendMessage(stream));

        client.Close();
    }

    static async Task GiveMessage(NetworkStream stream)
    {
        while(true)
        {
            var responseBuffer = new byte[1024];
            var bytesRead =  await stream.ReadAsync(responseBuffer, 0, responseBuffer.Length);
            if(bytesRead == 0) break;

            var response = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);
            Console.WriteLine(response);
        }
    }

    static async Task SendMessage(NetworkStream stream)
    {
        while(true)
        {
            var message = await Task.Run(() => Console.ReadLine());
            if(message == "close") break;

            var buffer = Encoding.UTF8.GetBytes(message);
            await stream.WriteAsync(buffer, 0, buffer.Length);
        }
    }
}