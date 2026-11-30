using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Models;

namespace TaskManagement.Data.Configurations
{
    public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
    {
        public void Configure(EntityTypeBuilder<Invitation> builder)
        {
            builder.Property(i => i.Email).HasMaxLength(100);
            builder.HasOne(i => i.Sender)
                .WithMany()
                .HasForeignKey(i => i.SenderId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Property(i => i.TokenHash).IsRequired().HasMaxLength(64);
            builder.HasIndex(i => i.TokenHash).IsUnique();
            builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        }
    }
}
