using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Servers;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class PlayerName(SaveServer saveServer) : IOnLoad
{
    private static SaveServer? _profiles;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        _profiles = saveServer;
        return Task.CompletedTask;
    }

    public static string Of(MongoId sessionId)
    {
        if (_profiles == null || !_profiles.ProfileExists(sessionId))
        {
            return sessionId.ToString();
        }

        string? name = _profiles.GetProfile(sessionId).CharacterData?.PmcData?.Info?.Nickname;
        return string.IsNullOrEmpty(name) ? sessionId.ToString() : name + " (" + sessionId + ")";
    }
}
