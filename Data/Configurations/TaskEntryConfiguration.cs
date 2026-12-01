using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Models;

namespace TaskManagement.Data.Configurations
{
    public class TaskEntryConfiguration : IEntityTypeConfiguration<TaskEntry>
    {
        public void Configure(EntityTypeBuilder<TaskEntry> builder)
        {
            builder.Property(te => te.Description).IsRequired().HasMaxLength(1000);
            builder.HasOne(te => te.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(te => te.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(te => te.CreatedBy)
                .WithMany()
                .HasForeignKey(te => te.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Property(te => te.Version)
                .IsRowVersion();
            builder.Property(t => t.IsDeleted).HasDefaultValue(false);
            builder.HasOne(te => te.DeletedBy)
                .WithMany() 
                .HasForeignKey(t => t.DeletedById)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
