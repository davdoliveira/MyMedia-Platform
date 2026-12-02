using Microsoft.AspNetCore.Mvc;
using TP.Backend.API.Controllers;
using TP.Backend.Data;
using TP.Backend.Data.Entidades;

namespace TP.Tests;

public class ProdutosControllerTests
{
    [Theory]
    [InlineData(100, 20, 120)]
    [InlineData(50, 0, 50)]
    [InlineData(80, 12.5, 90)]
    public async Task AprovarProduto_CalculaPrecoFinalComMargem(double precoBaseD, double margemD, double esperadoD)
    {
        // InlineData não converte de forma fiável para decimal, por isso converte-se aqui.
        var (precoBase, margem, esperado) = ((decimal)precoBaseD, (decimal)margemD, (decimal)esperadoD);
        var opcoes = TestHelpers.NovaBd();
        using (var ctx = new ApplicationDbContext(opcoes))
        {
            ctx.Produtos.Add(new Produto { Id = 1, Titulo = "Disco", PrecoBase = precoBase, Estado = ProdutoEstado.Pendente });
            await ctx.SaveChangesAsync();
        }

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var resultado = await new ProdutosController(ctx).AprovarProduto(1, margem);
            Assert.IsType<NoContentResult>(resultado);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        var produto = await verificacao.Produtos.FindAsync(1);
        Assert.NotNull(produto);
        Assert.Equal(esperado, produto!.PrecoFinal);
        Assert.Equal(margem, produto.MargemLucro);
        Assert.Equal(ProdutoEstado.Ativo, produto.Estado);
    }

    [Fact]
    public async Task AprovarProduto_ProdutoInexistente_Devolve404()
    {
        using var ctx = new ApplicationDbContext(TestHelpers.NovaBd());

        var resultado = await new ProdutosController(ctx).AprovarProduto(999, 10);

        Assert.IsType<NotFoundResult>(resultado);
    }
}
