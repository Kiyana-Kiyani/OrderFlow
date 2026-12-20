using FluentValidation;
using OrderFlow.Application.Common.Demo;

namespace OrderFlow.Application.Features.Auth.DemoLogin
{
    public class DemoLoginCommandValidator : AbstractValidator<DemoLoginCommand>
    {
        public DemoLoginCommandValidator()
        {
            RuleFor(x => x.Role)
                .Must(role => role is not null && DemoAccounts.EmailByRole.ContainsKey(role))
                .WithMessage("Role must be Customer, Owner or Courier.");
        }
    }
}
