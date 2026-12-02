using FluentValidation;

namespace OrderFlow.Application.Features.Orders.PlaceOrder
{
    public class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
    {
        public const int MaxItemsPerOrder = 50;
        public const int MaxQuantityPerItem = 99;
        public const int MaxAddressLength = 250;

        public PlaceOrderCommandValidator()
        {
            RuleFor(x => x.RestaurantId).NotEmpty();

            RuleFor(x => x.CustomerAddress)
                .NotEmpty()
                .MaximumLength(MaxAddressLength);

            RuleFor(x => x.CustomerLatitude).InclusiveBetween(-90, 90);
            RuleFor(x => x.CustomerLongitude).InclusiveBetween(-180, 180);

            RuleFor(x => x.Items).NotNull().NotEmpty();

            RuleFor(x => x.Items)
                .Must(items => items.Count <= MaxItemsPerOrder)
                .WithMessage($"An order can have at most {MaxItemsPerOrder} different items.")
                .Must(items => items.Select(i => i.MenuItemId).Distinct().Count() == items.Count)
                .WithMessage("Each menu item can only appear once. Use Quantity to order more.")
                .When(x => x.Items is not null);

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.MenuItemId)
                    .NotEmpty();

                item.RuleFor(i => i.Quantity)
                    .InclusiveBetween(1, MaxQuantityPerItem);
            });
        }
    }
}
