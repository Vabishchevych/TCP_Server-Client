using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Server;

class Program
{

    static public List<TcpClient> clients = new List<TcpClient>();
    static public List<string> clientNames = new List<string>();
    static public List<List<TcpClient>> clientChats = new List<List<TcpClient>>();

    static async Task Main()
    {
        // init and start server
        int port = 45445;
        TcpListener listener = new TcpListener(IPAddress.Any, port);

        Console.WriteLine("Start server");

        listener.Start();

        while(true)
        {
             // accept client
            var client = await listener.AcceptTcpClientAsync();

            _ = MessageFromClients(client);   
        }
    }

    static async Task MessageFromClients(TcpClient client)
    {

        var stream = client.GetStream();

        // add client's name
        var bufferName = new byte[1024];
        int nameByte;
        string name = "";

        while(true)
        {
            bufferName = new byte[1024];
            nameByte = await stream.ReadAsync(bufferName, 0, bufferName.Length);
            if(nameByte == 0) return;
            name = Encoding.UTF8.GetString(bufferName, 0, nameByte);
            bool isName = true;
            foreach(var i in clientNames)
            {
                if(i == name)
                {
                    await stream.WriteAsync([0],0,1);
                    isName = false;
                    break;
                }
            } 
            if(isName)
            {
                clients.Add(client);
                clientNames.Add(name);
                await stream.WriteAsync([1],0,1);
                break;
            } 
        }

        try
        {
            while(true)
            {
                // Buffering and message processing cycle
                var buffer = new byte[1024];
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if(bytesRead == 0) break;

                var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Console.WriteLine(message);

                if(message.Length >= 1 && message[0] == '/')
                {
                    if(message.Length >= 3 && message[1] == 'n' && message[2] == 'c') // creating a new chat
                    {
                        bool hasChat = false;
                        foreach(var i in clientChats)
                        {
                            foreach(var j in i)
                            {
                                if(j == client)
                                {
                                    hasChat = true;
                                    break;
                                }
                            }
                            if(hasChat) 
                            {
                                var errorClient = Encoding.UTF8.GetBytes("You are already in the chat. ");
                                await stream.WriteAsync(errorClient, 0, errorClient.Length);
                                break;
                            }
                        }
                        if(!hasChat)
                        {
                            List<TcpClient> clientsForNewChat = [client];
                            string nameAddClient = "";
                            message += ',';
                            try
                            {
                                for(int i=3; i<message.Length; ++i)
                                {
                                    if(message[i] != ',') nameAddClient += message[i];
                                    else
                                    {
                                        nameAddClient = nameAddClient.Trim();
                                        if(clientsForNewChat.IndexOf(clients[clientNames.IndexOf(nameAddClient)]) == -1)
                                        {
                                            bool clientHasChat = false;
                                            foreach(var c in clientChats)
                                            {
                                                foreach(var j in c)
                                                {
                                                    if(j == clients[clientNames.IndexOf(nameAddClient)])
                                                    {
                                                        clientHasChat = true;
                                                        break;
                                                    }
                                                }
                                                if(clientHasChat) 
                                                {
                                                    var errorClient = Encoding.UTF8.GetBytes("The client is already in another chat. ");
                                                    await stream.WriteAsync(errorClient, 0, errorClient.Length);
                                                    break;
                                                }
                                            }
                                            if(!clientHasChat) clientsForNewChat.Add(clients[clientNames.IndexOf(nameAddClient)]);
                                        }
                                        nameAddClient = "";
                                    }
                                }
                                if(clientsForNewChat.Count > 1) 
                                {
                                    clientChats.Add(clientsForNewChat);

                                    Console.Write("create new chat with ");
                                    foreach(var i in clientsForNewChat) 
                                    {
                                        Console.Write(clientNames[clients.IndexOf(i)] + " ");
                                        var messageClient = Encoding.UTF8.GetBytes("You’ve been added to a new chat. ");
                                        var streamClient = i.GetStream();
                                        await streamClient.WriteAsync(messageClient, 0, messageClient.Length);
                                    }
                                    Console.WriteLine("");
                                }
                                else
                                {
                                    var errorClient = Encoding.UTF8.GetBytes("Add more clients. ");
                                    await stream.WriteAsync(errorClient, 0, errorClient.Length);
                                }

                            } catch (ArgumentOutOfRangeException)
                            {
                                var errorName = Encoding.UTF8.GetBytes($"There is no client with the name {nameAddClient}. ");
                                await stream.WriteAsync(errorName, 0, errorName.Length);
                            }
                        }
                    } else if(message == "/exit") // exit a chat 
                    {
                        bool isInChat = false;
                        for(int l = 0; l<clientChats.Count; l++)
                        {
                            for(int ll=0; ll<clientChats[l].Count; ++ll)
                            {
                                if(clientChats[l][ll] == client) 
                                {
                                    clientChats[l].RemoveAt(ll);
                                    isInChat = true;
                                    if(clientChats[l].Count <= 1) clientChats.RemoveAt(l);
                                    break;
                                }
                            }
                            if(isInChat) break;
                        }
                        if(!isInChat)
                        {
                            var messageError = Encoding.UTF8.GetBytes("You are not in any chat. ");
                            await stream.WriteAsync(messageError, 0, messageError.Length);
                        }
                    } else if(message == "/help")
                    {
                        var messageHelp = Encoding.UTF8.GetBytes("To create a chat, enter \"/nc name, name\", where \"name\" refers to the people you want to add. To leave the chat, use the command \"/exit\".");
                        await stream.WriteAsync(messageHelp, 0, messageHelp.Length);
                    } else
                    {
                        var errorCommand = Encoding.UTF8.GetBytes("Unknown command or bad format.");
                        await stream.WriteAsync(errorCommand, 0, errorCommand.Length);
                    }
                } else // standard message
                {
                    int indexChat = -1;
                    foreach(var i in clientChats)
                    {
                        foreach(var j in i)
                        {
                            if(j == client) indexChat = clientChats.IndexOf(i);
                        }
                    }
                    if(indexChat != -1)
                    {
                        foreach(TcpClient i in clientChats[indexChat])
                        {
                            var bufferClient = Encoding.UTF8.GetBytes(name + ": " + message);
                            var streamSend = i.GetStream();
                            if(streamSend != stream) await streamSend.WriteAsync(bufferClient, 0, bufferClient.Length);
                        }

                        var response = Encoding.UTF8.GetBytes("✔");
                        await stream.WriteAsync(response, 0, response.Length);
                    } else
                    {
                        var errorName = Encoding.UTF8.GetBytes("You are not in any chat. ");
                        await stream.WriteAsync(errorName, 0, errorName.Length);
                    }
                }
            }
        } finally
        {
            for(int i=0; i<clientChats.Count; ++i)
            {
                if(clientChats[i].IndexOf(client) != -1) 
                {
                    clientChats[i].Remove(client);
                    if(clientChats[i].Count <= 1) clientChats.RemoveAt(i);
                    break;
                }
            }
            clients.Remove(client);
            clientNames.Remove(name);
            client.Close();
        }
    }
}