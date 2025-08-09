using System.ComponentModel.DataAnnotations;

namespace MiniBancoApi.Models
{
    public class Transaccion
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid CuentaId { get; set; }
        public string Tipo { get; set; }
        public decimal Monto { get; set; }
        public string Descripcion { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
    }
}
