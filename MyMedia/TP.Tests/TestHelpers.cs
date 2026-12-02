using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TP.Backend.Data;

namespace TP.Tests;

internal static class TestHelpers
{
    /// <summary>
    /// Cria opções para uma base de dados em memória com nome único.
    /// Contextos criados com as mesmas opções partilham os dados (simula a mesma BD).
    /// </summary>
    public static DbContextOptions<ApplicationDbContext> NovaBd() =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"mymedia-tests-{Guid.NewGuid()}")
            .Options;

    /// <summary>Dá ao controller um utilizador autenticado (como se o JWT já tivesse sido validado).</summary>
    public static T ComUtilizador<T>(this T controller, string userId) where T : ControllerBase
    {
        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, userId) },
            authenticationType: "teste");

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }
}
