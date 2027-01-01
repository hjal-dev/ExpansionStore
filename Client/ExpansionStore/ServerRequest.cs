using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SPT.Common.Http;

namespace ExpansionStore
{
    public static class ServerRequest
    {
        public static void Send<T>(string route, object body, string failure, Action<T> onAnswer)
            where T : class
        {
            string json = JsonConvert.SerializeObject(body);
            Task.Run(() => SendAsync(route, json, failure, onAnswer));
        }

        private static async Task SendAsync<T>(string route, string json, string failure, Action<T> onAnswer)
            where T : class
        {
            T answer = null;
            try
            {
                answer = JsonConvert.DeserializeObject<T>(await RequestHandler.PostJsonAsync(route, json));
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning(failure + ": " + error.Message);
            }

            ExpansionStoreClient.RunOnMainThread(() => onAnswer(answer));
        }
    }
}
