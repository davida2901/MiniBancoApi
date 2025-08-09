using System.ComponentModel.DataAnnotations;

namespace MiniBancoApi.Models
{
    public class Cuenta
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        [Required] public string Titular { get; set; }
        [Required] public string Moneda { get; set; }
        [Required] public decimal Saldo { get; set; } = 0;
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
        public List<Transaccion> Transacciones { get; set; } = new();
    }
}
