using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using TP.Backend.API.Controllers;

namespace TP.Tests;

public class AuthorizationTests
{
    private static readonly string[] MetodosQueAlteramDados = { "POST", "PUT", "DELETE", "PATCH" };

    [Fact]
    public void TodasAsAcoesQueAlteramDados_ExigemAutenticacao()
    {
        // Procura, por reflexão, todas as ações POST/PUT/DELETE/PATCH dos controllers da API
        // que não têm [Authorize] (nem no método nem na classe).
        // O AuthController fica de fora: register e login são anónimos por natureza.
        var desprotegidas = typeof(AuthController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t != typeof(AuthController))
            .SelectMany(t => t
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => (Tipo: t, Metodo: m)))
            .Where(x => x.Metodo.GetCustomAttributes<HttpMethodAttribute>()
                .SelectMany(a => a.HttpMethods)
                .Any(h => MetodosQueAlteramDados.Contains(h)))
            .Where(x => x.Metodo.GetCustomAttribute<AuthorizeAttribute>() == null
                     && x.Tipo.GetCustomAttribute<AuthorizeAttribute>() == null)
            .Select(x => $"{x.Tipo.Name}.{x.Metodo.Name}")
            .ToList();

        Assert.True(desprotegidas.Count == 0,
            "Ações que alteram dados sem [Authorize]: " + string.Join(", ", desprotegidas));
    }

    [Fact]
    public void AprovarProduto_SoOAdministradorPodeAprovar()
    {
        var atributo = typeof(ProdutosController)
            .GetMethod(nameof(ProdutosController.AprovarProduto))!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(atributo);
        Assert.Equal("Administrador", atributo!.Roles);
    }
}
