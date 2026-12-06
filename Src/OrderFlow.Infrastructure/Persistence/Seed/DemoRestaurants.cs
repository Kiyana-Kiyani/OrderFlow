namespace OrderFlow.Infrastructure.Persistence.Seed
{
    public record DemoMenuItem(string Name, decimal Price, string? Description = null);

    public record DemoRestaurant(
        string Name,
        string Address,
        double Latitude,
        double Longitude,
        string Description,
        IReadOnlyList<DemoMenuItem> Menu);

    public static class DemoRestaurants
    {
        public static readonly IReadOnlyList<DemoRestaurant> All =
        [
            new("Demo Pizza", "Oranienstraße 10, Berlin", 52.5010, 13.4190, "Stone-oven pizza.",
            [
                new("Margherita", 9.50m, "Tomato, mozzarella, basil"),
                new("Salami", 11.00m, "Tomato, mozzarella, salami"),
                new("Diavola", 12.00m, "Tomato, mozzarella, spicy salami, chili"),
                new("Quattro Formaggi", 12.50m, "Mozzarella, gorgonzola, parmesan, fontina"),
                new("Funghi", 10.50m, "Tomato, mozzarella, mushrooms"),
                new("Garlic Bread", 4.50m, "With herb butter"),
                new("Tiramisu", 5.50m),
            ]),
            new("Demo Bowls", "Kastanienallee 20, Berlin", 52.5380, 13.4100, "Fresh bowls and salads.",
            [
                new("Falafel Bowl", 10.50m, "Falafel, hummus, rice, salad"),
                new("Chicken Bowl", 12.00m, "Grilled chicken, rice, vegetables"),
                new("Salmon Poke Bowl", 13.50m, "Salmon, sushi rice, avocado, edamame, mango"),
                new("Tofu Teriyaki Bowl", 11.00m, "Crispy tofu, teriyaki sauce, rice, broccoli"),
                new("Greek Salad", 9.00m, "Feta, olives, tomato, cucumber, red onion"),
                new("Lemonade", 3.50m),
            ]),
            new("Kreuzberg Burger Co.", "Bergmannstraße 45, Berlin", 52.4890, 13.3950, "Smash burgers and crispy fries.",
            [
                new("Classic Cheeseburger", 11.50m, "Beef, cheddar, pickles, house sauce"),
                new("Smoky BBQ Burger", 13.00m, "Beef, bacon, onion rings, BBQ sauce"),
                new("Halloumi Burger", 12.00m, "Grilled halloumi, rocket, tomato, chili mayo"),
                new("Sweet Potato Fries", 4.50m, "With aioli"),
                new("Onion Rings", 4.00m),
                new("Chocolate Milkshake", 5.00m),
            ]),
            new("Sushi Mitte", "Torstraße 120, Berlin", 52.5290, 13.4010, "Sushi, maki and Japanese small plates.",
            [
                new("Salmon Nigiri", 5.50m, "2 pieces"),
                new("California Roll", 8.50m, "Crab, avocado, cucumber, 8 pieces"),
                new("Spicy Tuna Roll", 9.50m, "Tuna, chili mayo, spring onion, 8 pieces"),
                new("Vegetable Maki", 6.50m, "Cucumber, avocado, carrot, 8 pieces"),
                new("Miso Soup", 3.50m, "Tofu, wakame, spring onion"),
                new("Edamame", 4.00m, "With sea salt"),
                new("Green Tea", 3.00m),
            ]),
            new("Anatolia Grill", "Sonnenallee 60, Berlin", 52.4830, 13.4400, "Turkish grill classics from Neukölln.",
            [
                new("Chicken Döner Plate", 11.00m, "Chicken, rice, salad, garlic sauce"),
                new("Adana Kebab", 14.50m, "Spicy lamb skewer, bulgur, grilled pepper"),
                new("Falafel Wrap", 7.50m, "Falafel, hummus, salad, tahini"),
                new("Lahmacun", 6.00m, "Thin flatbread with spiced minced meat"),
                new("Ayran", 2.50m),
                new("Baklava", 4.50m, "3 pieces with pistachio"),
            ]),
            new("Saigon Kitchen", "Schönhauser Allee 150, Berlin", 52.5410, 13.4120, "Vietnamese street food.",
            [
                new("Pho Bo", 12.50m, "Beef noodle soup with fresh herbs"),
                new("Summer Rolls", 6.00m, "Rice paper, prawns, herbs, peanut sauce"),
                new("Bun Cha", 12.00m, "Grilled pork, rice noodles, fish sauce"),
                new("Tofu Curry", 11.00m, "Coconut curry, vegetables, jasmine rice"),
                new("Vietnamese Iced Coffee", 4.00m),
            ]),
            new("Curry Corner", "Warschauer Straße 30, Berlin", 52.5060, 13.4500, "Indian curries and fresh naan.",
            [
                new("Butter Chicken", 13.00m, "Chicken in creamy tomato sauce, rice"),
                new("Chana Masala", 10.50m, "Chickpea curry, rice"),
                new("Palak Paneer", 11.50m, "Spinach with cottage cheese, rice"),
                new("Garlic Naan", 3.00m),
                new("Mango Lassi", 4.00m),
            ]),
            new("Café Pastel", "Friedrichstraße 200, Berlin", 52.5080, 13.3900, "Brunch, coffee and cakes all day.",
            [
                new("Avocado Toast", 9.50m, "Sourdough, avocado, poached egg, chili flakes"),
                new("Shakshuka", 10.50m, "Eggs in spicy tomato sauce, bread"),
                new("Pancakes with Berries", 9.00m, "Maple syrup, fresh berries"),
                new("Croissant", 3.00m),
                new("Flat White", 3.80m),
                new("Cheesecake", 4.80m),
            ]),
        ];
    }
}
