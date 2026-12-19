using System.Reflection;
using Microsoft.AspNetCore.Http;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class QuietRequests(ISptLogger<QuietRequests> logger) : IOnLoad
{
    private const string RequestLogger = "SPTarkov.Server.Middleware.SptLoggerMiddleware";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                MethodInfo? method = assembly.GetType(RequestLogger)?.GetMethod("LogRequest");
                if (method != null)
                {
                    new QuietRequestsPatch(method).Enable();
                }
            }
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] the store's pictures stay in the server log: " + error.Message);
        }

        return Task.CompletedTask;
    }
}

[IgnoreAutoPatch]
public class QuietRequestsPatch(MethodInfo method) : AbstractPatch
{
    private static readonly PathString _pictures = new PathString("/files/shop");
    private static readonly PathString _pageFiles = new PathString("/ExpansionStore.Server");

    protected override MethodBase? GetTargetMethod()
    {
        return method;
    }

    [PatchPrefix]
    public static bool Prefix(HttpContext context)
    {
        PathString path = context.Request.Path;
        return !path.StartsWithSegments(_pictures) && !path.StartsWithSegments(_pageFiles);
    }
}
