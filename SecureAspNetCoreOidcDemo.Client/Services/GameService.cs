using SecureAspNetCoreOidcDemo.Client.Models;
using System.Net.Http.Json;

namespace SecureAspNetCoreOidcDemo.Client.Services
{
    public class GameService(HttpClient httpClient)
    {
        public async Task<List<Game>> GetAllGamesAsync()
        {
            return await httpClient.GetFromJsonAsync<List<Game>>("api/games") ?? new();
        }

        public async Task<Game?> GetGameAsync(int id)
        {
            return await httpClient.GetFromJsonAsync<Game>($"api/games/{id}");
        }

        public async Task<Game?> CreateGameAsync(Game game)
        {
            var response = await httpClient.PostAsJsonAsync("api/games", game);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<Game>()
                : null;
        }

        public async Task<bool> UpdateGameAsync(int id, Game game)
        {
            var response = await httpClient.PutAsJsonAsync($"api/games/{id}", game);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteGameAsync(int id)
        {
            var response = await httpClient.DeleteAsync($"api/games/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
