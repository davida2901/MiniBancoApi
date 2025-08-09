using System.ComponentModel.DataAnnotations;

namespace MiniBancoApi.Models.DTOs
{
    public class CuentaCreateDTO
    {
        [Required]public string Titular { get; set; }
        [Required]public string Moneda { get; set; }
        [Required]public decimal Saldo { get; set; }
    }
}
