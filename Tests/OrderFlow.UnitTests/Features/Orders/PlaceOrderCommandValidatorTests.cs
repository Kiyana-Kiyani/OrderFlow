using FluentAssertions;
using FluentValidation.TestHelper;
using OrderFlow.Application.Features.Orders.PlaceOrder;

namespace OrderFlow.UnitTests.Features.Orders
{
    public class PlaceOrderCommandValidatorTests
    {
        private readonly PlaceOrderCommandValidator _validator;

        public PlaceOrderCommandValidatorTests()
        {
            _validator = new PlaceOrderCommandValidator();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Validate_ShouldHaveError_WhenQuantityIsNotGreaterThanZero(int quantity)
        {
            // Arrange
            var command = new PlaceOrderCommand(
                RestaurantId: Guid.NewGuid(),
                Items: new List<PlaceOrderItemCommand>
                {
                    new PlaceOrderItemCommand(Guid.NewGuid(), quantity)
                },
                CustomerAddress: "Berlin Center",
                CustomerLatitude: 52.5200,
                CustomerLongitude: 13.4050
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor("Items[0].Quantity");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        public void Validate_ShouldNotHaveError_WhenCommandIsValid(int quantity)
        {
            // Arrange
            var command = new PlaceOrderCommand(
                RestaurantId: Guid.NewGuid(),
                Items: new List<PlaceOrderItemCommand>
                {
                    new PlaceOrderItemCommand(Guid.NewGuid(), quantity)
                },
                CustomerAddress: "Berlin Center",
                CustomerLatitude: 52.5200,
                CustomerLongitude: 13.4050
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor("Items[0].Quantity");
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenRestaurantIdIsEmpty()
        {
            // Arrange
            var command = new PlaceOrderCommand(
                RestaurantId: Guid.Empty,
                Items: new List<PlaceOrderItemCommand> { new PlaceOrderItemCommand(Guid.NewGuid(), 1) },
                CustomerAddress: "Berlin",
                CustomerLatitude: 52.5200,
                CustomerLongitude: 13.4050
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RestaurantId);
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenItemsListIsEmpty()
        {
            // Arrange
            var command = new PlaceOrderCommand(
                RestaurantId: Guid.NewGuid(),
                Items: new List<PlaceOrderItemCommand>(),
                CustomerAddress: "Berlin",
                CustomerLatitude: 52.5200,
                CustomerLongitude: 13.4050
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Items);
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenMenuItemIdIsEmpty()
        {
            // Arrange
            var command = new PlaceOrderCommand(
                RestaurantId: Guid.NewGuid(),
                Items: new List<PlaceOrderItemCommand>
                {
                    new PlaceOrderItemCommand(Guid.Empty, 1)
                },
                CustomerAddress: "Berlin",
                CustomerLatitude: 52.5200,
                CustomerLongitude: 13.4050
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor("Items[0].MenuItemId");
        }

        private static PlaceOrderCommand ValidCommand(
            List<PlaceOrderItemCommand>? items = null,
            string address = "Berlin Center",
            double latitude = 52.52,
            double longitude = 13.405) =>
            new(Guid.NewGuid(),
                items ?? new List<PlaceOrderItemCommand> { new(Guid.NewGuid(), 1) },
                address, latitude, longitude);

        [Fact]
        public void Validate_ShouldHaveError_WhenQuantityIsTooLarge()
        {
            var command = ValidCommand(items: new() { new(Guid.NewGuid(), PlaceOrderCommandValidator.MaxQuantityPerItem + 1) });

            _validator.TestValidate(command).ShouldHaveValidationErrorFor("Items[0].Quantity");
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenOrderHasTooManyItems()
        {
            var items = Enumerable.Range(0, PlaceOrderCommandValidator.MaxItemsPerOrder + 1)
                .Select(_ => new PlaceOrderItemCommand(Guid.NewGuid(), 1))
                .ToList();

            _validator.TestValidate(ValidCommand(items: items)).ShouldHaveValidationErrorFor(x => x.Items);
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenSameMenuItemAppearsTwice()
        {
            var pizzaId = Guid.NewGuid();
            var command = ValidCommand(items: new() { new(pizzaId, 1), new(pizzaId, 2) });

            _validator.TestValidate(command).ShouldHaveValidationErrorFor(x => x.Items);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_ShouldHaveError_WhenAddressIsEmpty(string address)
        {
            _validator.TestValidate(ValidCommand(address: address)).ShouldHaveValidationErrorFor(x => x.CustomerAddress);
        }

        [Fact]
        public void Validate_ShouldHaveError_WhenAddressIsTooLong()
        {
            var address = new string('a', PlaceOrderCommandValidator.MaxAddressLength + 1);

            _validator.TestValidate(ValidCommand(address: address)).ShouldHaveValidationErrorFor(x => x.CustomerAddress);
        }

        [Theory]
        [InlineData(91, 13.4)]
        [InlineData(-91, 13.4)]
        [InlineData(52.5, 181)]
        [InlineData(52.5, -181)]
        public void Validate_ShouldHaveError_WhenCoordinatesAreOutOfRange(double latitude, double longitude)
        {
            var result = _validator.TestValidate(ValidCommand(latitude: latitude, longitude: longitude));

            result.Errors.Should().Contain(e =>
                e.PropertyName == nameof(PlaceOrderCommand.CustomerLatitude) ||
                e.PropertyName == nameof(PlaceOrderCommand.CustomerLongitude));
        }

        [Fact]
        public void Validate_ShouldNotHaveErrors_ForAValidOrder()
        {
            _validator.TestValidate(ValidCommand()).ShouldNotHaveAnyValidationErrors();
        }
    }
}