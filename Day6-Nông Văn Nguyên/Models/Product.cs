using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Day6_N\u00F4ng_V\u0103n_Nguy\u00EAn.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string? Name { get; set; }

        [Range(0.01, 10000.00)]
        [Column(TypeName = "decimal(7, 2)")]
        public decimal Price { get; set; }

        public string? Description { get; set; }
    }
}
