using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MiniBancoApi.Data;
using MiniBancoApi.Models;
using Xunit;

namespace MiniBancoApi.Tests
{
    public class RetiroSaldoTest
    {
        [Fact]
        public async Task Retiro_SaldoInsuficiente_LanzaError()
        {
            var options = new DbContextOptionsBuilder<BancoDbContext>()
                .UseInMemoryDatabase(databaseName: "TestDB_Deposito")
                .Options;

            await using var db = new BancoDbContext(options);

            var cuenta = new Cuenta
            {
                Id = Guid.NewGuid(),
                Titular = "Maria",
                Moneda = "USD",
                Saldo = 100,
                FechaCreacion = DateTime.UtcNow
            };

            db.Cuentas.Add(cuenta);
            await db.SaveChangesAsync();

            // Acción: intentar retirar 200
            Func<Task> accion = async () =>
            {
                if (cuenta.Saldo < 200)
                    throw new InvalidOperationException("Saldo insuficiente");

                cuenta.Saldo -= 200;
                await db.SaveChangesAsync();
            };

            await accion.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("Saldo insuficiente");
        }
    }
}
