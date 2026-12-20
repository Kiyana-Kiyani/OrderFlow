using MediatR;
using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Features.Auth.DemoLogin
{
    public record DemoLoginCommand(string Role) : IRequest<AuthResult>;
}
