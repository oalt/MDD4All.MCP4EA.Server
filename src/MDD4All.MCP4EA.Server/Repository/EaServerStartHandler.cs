using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MDD4All.MCP4EA.DataModels.Contracts;

namespace MDD4All.MCP4EA.Server.Repository
{
    // Starts the EA server if a request cannot reach it and then sends the request again. This is
    // only done for refused connections: in that case the request has never been received, so
    // repeating it cannot apply a model change twice.
    public class EaServerStartHandler : DelegatingHandler
    {
        private readonly EaServerLauncher _launcher;

        public EaServerStartHandler(EaServerLauncher launcher) : base(new HttpClientHandler())
        {
            _launcher = launcher;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                                                                     CancellationToken cancellationToken)
        {
            HttpResponseMessage result;

            await _launcher.EnsureInstalledAsync(cancellationToken);

            // The token is only meant for an EA server on this computer.
            if (request.RequestUri is { IsLoopback: true })
            {
                request.Headers.Add(EaServerAccessToken.HeaderName, EaServerAccessToken.GetOrCreate());
            }

            try
            {
                result = await base.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException exception) when (IsConnectionRefused(exception))
            {
                await _launcher.EnsureStartedAsync(cancellationToken);
                result = await base.SendAsync(request, cancellationToken);
            }

            return result;
        }

        private static bool IsConnectionRefused(HttpRequestException exception)
        {
            bool result = exception.InnerException is SocketException socketException
                          && socketException.SocketErrorCode == SocketError.ConnectionRefused;

            return result;
        }
    }
}
