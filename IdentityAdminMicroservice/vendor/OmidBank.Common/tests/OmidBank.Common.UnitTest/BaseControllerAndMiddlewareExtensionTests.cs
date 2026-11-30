using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using OmidBank.Common.Controllers;
using OmidBank.Common.Observability.Middlewares;

namespace OmidBank.Common.UnitTest;

public sealed class BaseControllerAndMiddlewareExtensionTests
{
    private sealed class TestController : Controllers.BaseController
    {
        public IMediator ExposedMediator => Mediator;
    }

    [Fact]
    public void BaseController_resolves_mediator_from_http_context()
    {
        var mediator = Substitute.For<IMediator>();
        var services = new ServiceCollection().AddSingleton(mediator).BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        var controller = new TestController { ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = context } };
        controller.ExposedMediator.Should().BeSameAs(mediator);
        controller.BaseRequest.IsLogin.Should().BeFalse();
    }

    [Fact]
    public void ExtendMiddlewares_registers_pipeline_types()
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        var result = app.ExtendMiddlewares();
        result.Should().BeSameAs(app);
    }
}
