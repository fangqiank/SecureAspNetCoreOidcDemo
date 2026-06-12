using System.ComponentModel.DataAnnotations;

namespace SecureAspNetCoreOidcDemo.Api.Models
{
    public class Game
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 1)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Genre { get; set; } = string.Empty;

        [Range(0, 999999.99)]
        public decimal Price { get; set; }
    }
}
