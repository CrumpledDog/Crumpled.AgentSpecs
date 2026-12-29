using System.Reflection;
using Crumpled.AgentSpecs.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crumpled.AgentSpecs.Tests;

public class ControllerConventionTests
{
    public static TheoryData<Type> Controllers()
    {
        var data = new TheoryData<Type>();
        foreach (var type in typeof(CrumpledAgentSpecsApiControllerBase).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)))
        {
            data.Add(type);
        }

        return data;
    }

    // Backoffice routing alone only requires a signed-in user, so every controller needs its own policy.
    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_has_an_authorization_policy(Type controller) =>
        Assert.Contains(
            controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true),
            attribute => !string.IsNullOrWhiteSpace(attribute.Policy));

    // Umbraco adds the 403 response to the OpenAPI document itself. On newer majors a second one breaks the document.
    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_does_not_declare_a_403_response(Type controller)
    {
        var declared = controller.GetCustomAttributes<ProducesResponseTypeAttribute>(inherit: true)
            .Concat(controller.GetMethods().SelectMany(method => method.GetCustomAttributes<ProducesResponseTypeAttribute>(inherit: true)));

        Assert.DoesNotContain(declared, attribute => attribute.StatusCode == StatusCodes.Status403Forbidden);
    }
}
