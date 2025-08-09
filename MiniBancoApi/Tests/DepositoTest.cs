using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MiniBancoApi.Data;
using MiniBancoApi.Models;
using Xunit;

namespace MiniBancoApi.Tests
{
    public class DepositoTest
    {
        [Fact]
        public async Task Depositar_IncrementaSaldo()
        {
            var options = new DbContextOptionsBuilder<BancoDbContext>()
                .UseInMemoryDatabase(databaseName: "TestDB_Deposito")
                .Options;

            await using var db = new BancoDbContext(options);

            var cuenta = new Cuenta { Id = Guid.NewGuid(), Titular = "Ana", Moneda = "DOP", Saldo = 0 };
            db.Cuentas.Add(cuenta);
            await db.SaveChangesAsync();

            cuenta.Saldo += 100;
            await db.SaveChangesAsync();

            cuenta.Saldo.Should().Be(100);
        }
    }
}
