using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReadIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Restaurants_OwnerUserId",
                table: "Restaurants",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOrders_CourierUserId_Status",
                table: "CustomerOrders",
                columns: new[] { "CourierUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOrders_CustomerUserId_CreatedAt",
                table: "CustomerOrders",
                columns: new[] { "CustomerUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOrders_RestaurantId_CreatedAt",
                table: "CustomerOrders",
                columns: new[] { "RestaurantId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOrders_Status_CourierUserId",
                table: "CustomerOrders",
                columns: new[] { "Status", "CourierUserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Restaurants_OwnerUserId",
                table: "Restaurants");

            migrationBuilder.DropIndex(
                name: "IX_CustomerOrders_CourierUserId_Status",
                table: "CustomerOrders");

            migrationBuilder.DropIndex(
                name: "IX_CustomerOrders_CustomerUserId_CreatedAt",
                table: "CustomerOrders");

            migrationBuilder.DropIndex(
                name: "IX_CustomerOrders_RestaurantId_CreatedAt",
                table: "CustomerOrders");

            migrationBuilder.DropIndex(
                name: "IX_CustomerOrders_Status_CourierUserId",
                table: "CustomerOrders");
        }
    }
}
