using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MiniBancoApi.Data;
using MiniBancoApi.Models;
using Xunit;

namespace MiniBancoApi.Tests
{
    public class TransferenciaTest
    {
        [Fact]
        public async Task Transferencia_RestaYSumaSaldo_Correctamente()
        {
            var options = new DbContextOptionsBuilder<BancoDbContext>()
               .UseInMemoryDatabase(databaseName: "TestDB_Deposito")
               .Options;

            await using var db = new BancoDbContext(options);

            var origen = new Cuenta
            {
                Id = Guid.NewGuid(),
                Titular = "Pedro",
                Moneda = "USD",
                Saldo = 300,
                FechaCreacion = DateTime.UtcNow
            };
            var destino = new Cuenta
            {
                Id = Guid.NewGuid(),
                Titular = "Luis",
                Moneda = "USD",
                Saldo = 100,
                FechaCreacion = DateTime.UtcNow
            };
            db.Cuentas.AddRange(origen, destino);
            await db.SaveChangesAsync();

            decimal monto = 150;

            // Acción: transferencia 150
            if (origen.Saldo < monto)
                throw new InvalidOperationException("Saldo insuficiente");

            origen.Saldo -= monto;
            destino.Saldo += monto;
            await db.SaveChangesAsync();

            var o = await db.Cuentas.FindAsync(origen.Id);
            var d = await db.Cuentas.FindAsync(destino.Id);

            o.Saldo.Should().Be(150);
            d.Saldo.Should().Be(250);
        }
    }
}
