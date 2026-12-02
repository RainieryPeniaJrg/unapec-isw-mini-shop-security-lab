using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniShop.Api.Models;

namespace MiniShop.Api.Data.Configurations;

internal sealed class UserSecurityConfiguration : IEntityTypeConfiguration<UserSecurity>
{
    public void Configure(EntityTypeBuilder<UserSecurity> builder)
    {
        builder.ToTable("UserSecurity");
        builder.HasKey(x => x.UserId);
        builder.HasOne<User>().WithOne().HasForeignKey<UserSecurity>(x => x.UserId);
    }
}
