using Microsoft.EntityFrameworkCore;
using MiniBancoApi.Models;

namespace MiniBancoApi.Data
{
    public partial class BancoDbContext(DbContextOptions<BancoDbContext> options) : DbContext(options)
    {
        public DbSet<Cuenta> Cuentas => Set<Cuenta>();
        public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    }
}
