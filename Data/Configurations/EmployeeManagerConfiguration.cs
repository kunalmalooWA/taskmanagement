using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Models;

namespace TaskManagement.Data.Configurations
{
    public class EmployeeManagerConfiguration : IEntityTypeConfiguration<EmployeeManager>
    {
        public void Configure(EntityTypeBuilder<EmployeeManager> builder)
        {
            builder.HasKey(em => new { em.ManagerId, em.EmployeeId });
            builder.HasOne(em => em.Manager)
                .WithMany()
                .HasForeignKey(em => em.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(em => em.Employee)
                .WithMany()
                .HasForeignKey(em => em.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(em => em.RemovedBy)
               .WithMany()
               .HasForeignKey(em => em.RemovedById)
               .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
