using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TP.Backend.API.Controllers;
using TP.Backend.Data;
using TP.Backend.Data.Entidades;
using TP.Shared.RCL.DTOs;

namespace TP.Tests;

public class EncomendasControllerTests
{
    private static async Task SemearProduto(DbContextOptions<ApplicationDbContext> opcoes, int id, int stock, decimal precoFinal)
    {
        using var ctx = new ApplicationDbContext(opcoes);
        ctx.Produtos.Add(new Produto
        {
            Id = id,
            Titulo = $"Produto {id}",
            PrecoBase = precoFinal,
            PrecoFinal = precoFinal,
            Stock = stock,
            Estado = ProdutoEstado.Ativo
        });
        await ctx.SaveChangesAsync();
    }

    // ---------- Checkout ----------

    [Fact]
    public async Task Checkout_CarrinhoVazio_Devolve400()
    {
        using var ctx = new ApplicationDbContext(TestHelpers.NovaBd());
        var controller = new EncomendasController(ctx).ComUtilizador("cliente-1");

        var resultado = await controller.Checkout(new List<CarrinhoItemDto>());

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    [Fact]
    public async Task Checkout_StockInsuficiente_Devolve400_ENaoGravaEncomenda()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 2, precoFinal: 10m);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var controller = new EncomendasController(ctx).ComUtilizador("cliente-1");
            var resultado = await controller.Checkout(new List<CarrinhoItemDto>
            {
                new() { ProdutoId = 1, Titulo = "Produto 1", Quantidade = 5 }
            });

            Assert.IsType<BadRequestObjectResult>(resultado);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        Assert.Empty(verificacao.Encomendas);
    }

    [Fact]
    public async Task Checkout_UsaPrecoDaBaseDeDados_NaoODoCliente()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 10, precoFinal: 50m);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var controller = new EncomendasController(ctx).ComUtilizador("cliente-1");
            var resultado = await controller.Checkout(new List<CarrinhoItemDto>
            {
                // O cliente tenta enviar um preço adulterado (0,01 €)
                new() { ProdutoId = 1, Titulo = "Produto 1", Quantidade = 2, PrecoUnitario = 0.01m }
            });

            Assert.IsType<OkObjectResult>(resultado);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        var encomenda = Assert.Single(verificacao.Encomendas);
        Assert.Equal(100m, encomenda.Total);          // 2 x 50 €, preço da BD
        Assert.Equal("Pendente", encomenda.Estado);
        Assert.Equal("cliente-1", encomenda.ClienteId);
    }

    [Fact]
    public async Task Checkout_NaoDesconta_StockAteSerExpedida()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 10, precoFinal: 5m);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var controller = new EncomendasController(ctx).ComUtilizador("cliente-1");
            await controller.Checkout(new List<CarrinhoItemDto>
            {
                new() { ProdutoId = 1, Titulo = "Produto 1", Quantidade = 3 }
            });
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        Assert.Equal(10, (await verificacao.Produtos.FindAsync(1))!.Stock);
    }

    // ---------- Expedição (AlterarEstadoEncomenda) ----------

    private static async Task<int> SemearEncomenda(DbContextOptions<ApplicationDbContext> opcoes, int produtoId, int quantidade)
    {
        using var ctx = new ApplicationDbContext(opcoes);
        var encomenda = new Encomenda
        {
            ClienteId = "cliente-1",
            Estado = "Pendente",
            Itens = new List<ItemEncomenda>
            {
                new() { ProdutoId = produtoId, Quantidade = quantidade, PrecoUnitario = 10m }
            }
        };
        ctx.Encomendas.Add(encomenda);
        await ctx.SaveChangesAsync();
        return encomenda.Id;
    }

    [Fact]
    public async Task Expedir_DescontaStock_EMarcaComoPaga()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 10, precoFinal: 10m);
        var encomendaId = await SemearEncomenda(opcoes, produtoId: 1, quantidade: 3);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var resultado = await new EncomendasController(ctx).AlterarEstadoEncomenda(encomendaId, "Expedida");
            Assert.IsType<OkObjectResult>(resultado);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        var produto = await verificacao.Produtos.FindAsync(1);
        var encomenda = await verificacao.Encomendas.FindAsync(encomendaId);
        Assert.Equal(7, produto!.Stock);
        Assert.Equal(ProdutoEstado.Ativo, produto.Estado);
        Assert.Equal("Expedida", encomenda!.Estado);
        Assert.True(encomenda.EstaPaga);
    }

    [Fact]
    public async Task Expedir_QuandoStockChegaAZero_InativaOProduto()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 3, precoFinal: 10m);
        var encomendaId = await SemearEncomenda(opcoes, produtoId: 1, quantidade: 3);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            await new EncomendasController(ctx).AlterarEstadoEncomenda(encomendaId, "Expedida");
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        var produto = await verificacao.Produtos.FindAsync(1);
        Assert.Equal(0, produto!.Stock);
        Assert.Equal(ProdutoEstado.Inativo, produto.Estado);
    }

    [Fact]
    public async Task Expedir_SemStockSuficiente_Devolve400_ESemAlterarNada()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 1, precoFinal: 10m);
        var encomendaId = await SemearEncomenda(opcoes, produtoId: 1, quantidade: 3);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var resultado = await new EncomendasController(ctx).AlterarEstadoEncomenda(encomendaId, "Expedida");
            Assert.IsType<BadRequestObjectResult>(resultado);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        Assert.Equal(1, (await verificacao.Produtos.FindAsync(1))!.Stock);
        Assert.Equal("Pendente", (await verificacao.Encomendas.FindAsync(encomendaId))!.Estado);
    }

    [Fact]
    public async Task Expedir_DuasVezes_Devolve400()
    {
        var opcoes = TestHelpers.NovaBd();
        await SemearProduto(opcoes, id: 1, stock: 10, precoFinal: 10m);
        var encomendaId = await SemearEncomenda(opcoes, produtoId: 1, quantidade: 2);

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            await new EncomendasController(ctx).AlterarEstadoEncomenda(encomendaId, "Expedida");
        }

        using (var ctx = new ApplicationDbContext(opcoes))
        {
            var segunda = await new EncomendasController(ctx).AlterarEstadoEncomenda(encomendaId, "Expedida");
            Assert.IsType<BadRequestObjectResult>(segunda);
        }

        using var verificacao = new ApplicationDbContext(opcoes);
        Assert.Equal(8, (await verificacao.Produtos.FindAsync(1))!.Stock); // descontou só uma vez
    }

    // ---------- Autorização ----------

    [Fact]
    public void AlterarEstadoEncomenda_SoAceitaRolesQueExistem()
    {
        // O token JWT leva como role o nome do enum UserType (ver AuthController).
        // Se o [Authorize] referir um nome que não existe (ex.: com acento), ninguém passa.
        var atributo = typeof(EncomendasController)
            .GetMethod(nameof(EncomendasController.AlterarEstadoEncomenda))!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(atributo);
        var rolesValidos = Enum.GetNames<UserType>();
        foreach (var role in atributo!.Roles!.Split(',', StringSplitOptions.TrimEntries))
        {
            Assert.Contains(role, rolesValidos);
        }
    }
}
