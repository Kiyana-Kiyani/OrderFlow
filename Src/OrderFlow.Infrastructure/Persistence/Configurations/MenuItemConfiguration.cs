using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Domain.Entities;

namespace OrderFlow.Infrastructure.Persistence.Configurations
{
    public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
    {
        public void Configure(EntityTypeBuilder<MenuItem> builder)
        {
            builder.HasKey(mi => mi.Id);

            // The domain creates the id (Guid.NewGuid()), so EF must not treat a set id as "already saved".
            // Without this, a new item added to an existing restaurant is sent as an UPDATE instead of an INSERT.
            builder.Property(mi => mi.Id).ValueGeneratedNever();
            builder.Property(mi => mi.Name).IsRequired().HasMaxLength(100);
            builder.Property(mi => mi.Description).HasMaxLength(500);
            builder.Property(mi => mi.Price).HasColumnType("decimal(18,2)");
            builder.Property(mi => mi.RestaurantId).IsRequired();

            builder.HasIndex(mi => new { mi.RestaurantId, mi.Name }).IsUnique();

        }
    }
}
