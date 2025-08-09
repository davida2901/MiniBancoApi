namespace MiniBancoApi.Models.DTOs
{
    public class TransferenciaDTO
    {
        public Guid OrigenId { get; set; }
        public Guid DestinoId { get; set; }
        public decimal Monto { get; set; }
        public string Descripcion { get; set; }
    }
}
