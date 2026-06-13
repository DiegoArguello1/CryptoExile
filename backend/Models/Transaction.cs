using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CrytoExile.Backend.Models;

public class Transaction
{
    public int Id { get; set; }

    [Required]
    public int ClientId { get; set; }

    [Required]
    public string CryptoCode { get; set; } = string.Empty;

    [Required]
    [RegularExpression("purchase|sale", ErrorMessage = "La acción debe ser 'purchase' o 'sale'")]
    public string Action { get; set; } = string.Empty;

    [Required]
    [Range(0.00000001, double.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")]
    [Column(TypeName = "decimal(18, 8)")]
    public decimal CryptoAmount { get; set; }

    [Required]
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Money { get; set; }

    [Required]
    public DateTime DateTime { get; set; }

    public Client? Client { get; set; }
}
