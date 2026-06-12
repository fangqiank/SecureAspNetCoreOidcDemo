using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureAspNetCoreOidcDemo.Api.Models;

namespace SecureAspNetCoreOidcDemo.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GamesController : ControllerBase
    {
        private static readonly List<Game> _games = new()
        {
            new Game { Id = 1, Title = "Cyberpunk 2077", Genre = "RPG", Price = 59.99m },
            new Game { Id = 2, Title = "Elden Ring", Genre = "Action RPG", Price = 69.99m },
            new Game { Id = 3, Title = "Starfield", Genre = "Sci-Fi RPG", Price = 69.99m }
        };

        private static readonly object _lock = new();
        private static int _nextId = 4;

        [HttpGet]
        [Authorize(Policy = "read_access")]
        public ActionResult<IEnumerable<Game>> GetAllGames()
        {
            lock (_lock)
            {
                return Ok(_games.ToList());
            }
        }

        [HttpGet("{id}")]
        [Authorize(Policy = "read_access")]
        public ActionResult<Game> GetGame(int id)
        {
            lock (_lock)
            {
                var game = _games.FirstOrDefault(g => g.Id == id);
                return game == null ? (ActionResult<Game>)NotFound() : (ActionResult<Game>)Ok(game);
            }
        }

        [HttpPost]
        [Authorize(Policy = "write_access")]
        public ActionResult<Game> CreateGame([FromBody] Game game)
        {
            lock (_lock)
            {
                game.Id = _nextId++;
                _games.Add(game);
                return CreatedAtAction(nameof(GetGame), new { id = game.Id }, game);
            }
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "write_access")]
        public IActionResult UpdateGame(int id, [FromBody] Game game)
        {
            lock (_lock)
            {
                var existingGame = _games.FirstOrDefault(g => g.Id == id);
                if (existingGame == null)
                {
                    return NotFound();
                }

                existingGame.Title = game.Title;
                existingGame.Genre = game.Genre;
                existingGame.Price = game.Price;

                return NoContent();
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "write_access")]
        public IActionResult DeleteGame(int id)
        {
            lock (_lock)
            {
                var game = _games.FirstOrDefault(g => g.Id == id);
                if (game == null)
                {
                    return NotFound();
                }

                _games.Remove(game);
                return NoContent();
            }
        }
    }
}
