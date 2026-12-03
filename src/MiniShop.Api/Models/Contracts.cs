using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
namespace MiniShop.Api.Models;
/// <summary>Account credentials and a six-digit second factor.</summary>
public sealed record LoginRequest(
    [Required, RegularExpression(@"[a-zA-Z0-9_.@-]{1,64}")] string Username,
    [Required, MaxLength(256)] string Password,
    [RegularExpression(@"[0-9]{6}")] string? Totp);
public sealed record RefreshRequest([Required, RegularExpression(@"[A-Za-z0-9_-]{43}")] string RefreshToken);
public sealed record SessionResponse(string Token, string RefreshToken, int ExpiresIn, UserResponse User);
/// <summary>Product fields accepted from a seller.</summary>
public sealed record ProductRequest(
    [Required, MaxLength(120)] string Name,
    [MaxLength(2000)] string? Description,
    [property: JsonRequired]
    [Range(1, 100000000)] int PriceCents);
/// <summary>Public product data.</summary>
public sealed record ProductResponse(int Id, string Name, string Description, int PriceCents, int SellerId);
/// <summary>A persisted product comment.</summary>
public sealed record CommentResponse(int Id, int ProductId, int UserId, string Username, string Body);
/// <summary>Comment content stored as text.</summary>
public sealed record CommentRequest([Required, MaxLength(4000)] string Body);
/// <summary>A cart line addition.</summary>
public sealed record AddItemRequest(
    [property: JsonRequired]
    [Range(1, int.MaxValue)] int ProductId,
    [property: JsonRequired]
    [Range(1, 99)] int Quantity);
/// <summary>A laboratory quantity update.</summary>
public sealed record QuantityRequest([property: JsonRequired][Range(1, 99)] int Quantity);
/// <summary>Cart to convert into an order.</summary>
public sealed record CheckoutRequest([property: JsonRequired][Range(1, int.MaxValue)] int CartId);
/// <summary>Cart or frozen order line.</summary>
public sealed record LineResponse(int Id, int ProductId, string Name, int PriceCents, int Quantity);
/// <summary>Cart with owner and calculated total.</summary>
public sealed record CartResponse(int Id, int UserId, List<LineResponse> Items, long TotalCents);
/// <summary>Order snapshot with original prices.</summary>
public sealed record OrderResponse(int Id, int UserId, DateTimeOffset CreatedAt, List<LineResponse> Items, long TotalCents);
/// <summary>Administrative synthetic user identity.</summary>
public sealed record UserResponse(int Id, string Username, string Role);
/// <summary>Read-only administrative dashboard.</summary>
public sealed record AdminResponse(List<UserResponse> Users, List<ProductResponse> Products, List<OrderResponse> Orders);
