using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniShop.Api.Models;

namespace MiniShop.Api.Data;

public sealed class LabDataSeeder(
    ShopDbContext db, IPasswordHasher<User> passwordHasher, IConfiguration? configuration = null) : ILabDataSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (configuration is not null && !configuration.GetValue<bool>("Demo:Seed"))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(418391024)", cancellationToken);
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var users = await SeedUsersAsync(cancellationToken);
        var (products, carts) = await SeedCatalogueAndCartsAsync(users, cancellationToken);
        await SeedCustomerResourcesAsync(users, products, carts, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<List<User>> SeedUsersAsync(CancellationToken cancellationToken)
    {
        var accounts = new[]
        {
            ("cliente-a", "LabClienteA2026!", "Cliente"),
            ("cliente-b", "LabClienteB2026!", "Cliente"),
            ("cliente-xss", "LabXss2026!", "Cliente"),
            ("cliente-brute", "LabPass2026!", "Cliente"),
            ("vendedor-lab", "LabSeller2026!", "Vendedor"),
            ("admin-lab", "LabAdmin2026!", "Admin")
        };

        var users = new List<User>();
        foreach (var (username, password, role) in accounts)
        {
            var user = new User { Username = username, Role = role, PasswordHash = "" };
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            users.Add(user);
        }

        db.Users.AddRange(users);
        await db.SaveChangesAsync(cancellationToken);
        return users;
    }

    private async Task<(Product[] Products, Cart[] Carts)> SeedCatalogueAndCartsAsync(
        List<User> users, CancellationToken cancellationToken)
    {
        var sellerId = users.Single(user => user.Role == "Vendedor").Id;
        Product[] products =
        [
            new() { Name = "Teclado demo", Description = "Teclado ficticio de laboratorio.", PriceCents = 250000, SellerId = sellerId },
            new() { Name = "Ratón demo", Description = "Ratón para prácticas académicas.", PriceCents = 95000, SellerId = sellerId },
            new() { Name = "Cuaderno de pruebas", Description = "Producto sintético para búsqueda.", PriceCents = 15000, SellerId = sellerId }
        ];
        var carts = users.Where(user => user.Role == "Cliente").Select(user => new Cart { UserId = user.Id }).ToArray();
        db.Products.AddRange(products);
        db.Carts.AddRange(carts);

        await db.SaveChangesAsync(cancellationToken);
        return (products, carts);
    }

    private async Task SeedCustomerResourcesAsync(List<User> users, Product[] products, Cart[] carts, CancellationToken cancellationToken)
    {
        db.CartItems.AddRange(
            new CartItem { CartId = carts[0].Id, UserId = users[0].Id, ProductId = products[0].Id, Quantity = 1 },
            new CartItem { CartId = carts[1].Id, UserId = users[1].Id, ProductId = products[1].Id, Quantity = 1 });
        db.Comments.Add(new ProductComment { ProductId = products[0].Id, UserId = users[1].Id, Body = "Comentario sintético de bienvenida." });
        db.Orders.AddRange(
            SeedOrder(users[0], products[0]), SeedOrder(users[1], products[1]));

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Order SeedOrder(User user, Product product) => new()
    {
        UserId = user.Id,
        Items = [new OrderItem { ProductId = product.Id, Name = product.Name, PriceCents = product.PriceCents, Quantity = 1 }]
    };
}
