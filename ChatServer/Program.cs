using ChatServer.Core;

namespace ChatServer
{
    class Program
    {
        static async Task Main()
        {
            var server = new Server(8888);

            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            await server.StartAsync(cts.Token);
        }
    }
}

