using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Project.Models;

public partial class VelsoirLeGoutContext : DbContext
{
    public VelsoirLeGoutContext()
    {
    }

    public VelsoirLeGoutContext(DbContextOptions<VelsoirLeGoutContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CartLine> CartLines { get; set; }

    public virtual DbSet<CatererNotification> CatererNotifications { get; set; }

    public virtual DbSet<CatererProfile> CatererProfiles { get; set; }

    public virtual DbSet<CustomizationGroup> CustomizationGroups { get; set; }

    public virtual DbSet<CustomizationOption> CustomizationOptions { get; set; }

    public virtual DbSet<MenuItem> MenuItems { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<OrderItemCustomization> OrderItemCustomizations { get; set; }

    public virtual DbSet<Rating> Ratings { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SystemLog> SystemLogs { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Intentionally empty.
        // The connection string is configured in Program.cs through appsettings,
        // environment variables, or .NET User Secrets.
        // This keeps real database credentials out of the public repository.
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CartLine>(entity =>
        {
            entity.HasIndex(e => e.UserId, "IX_CartLines_UserId");
            entity.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<MenuItem>().WithMany().HasForeignKey(e => e.MenuItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CatererNotification>(entity =>
        {
            entity.HasKey(e => e.CatererNotificationId).HasName("PK__CatererN__87F78D19331435DB");

            entity.HasIndex(e => new { e.CatererProfileId, e.IsRead, e.CreatedAt }, "IX_CatererNotifications_CatererProfileId_IsRead_CreatedAt").IsDescending(false, false, true);

            entity.HasIndex(e => new { e.OrderId, e.NotificationType }, "IX_CatererNotifications_OrderId_Type");

            entity.Property(e => e.ActionUrl).HasMaxLength(300);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())", "DF_CatererNotifications_CreatedAt")
                .HasColumnType("datetime");
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.NotificationType).HasMaxLength(50);
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.CatererProfile).WithMany(p => p.CatererNotifications)
                .HasForeignKey(d => d.CatererProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CatererNotifications_CatererProfiles");

            entity.HasOne(d => d.Order).WithMany(p => p.CatererNotifications)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_CatererNotifications_Orders");

            entity.HasOne(d => d.SenderUser).WithMany(p => p.CatererNotifications)
                .HasForeignKey(d => d.SenderUserId)
                .HasConstraintName("FK_CatererNotifications_Users");
        });

        modelBuilder.Entity<CatererProfile>(entity =>
        {
            entity.HasKey(e => e.CatererProfileId).HasName("PK__CatererP__005990C342140B20");

            entity.HasIndex(e => e.UserId, "UQ__CatererP__1788CC4DFE4236C3").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.BrandName).HasMaxLength(150);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsApproved).HasDefaultValue(false);
            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.ProfileImagePath).HasMaxLength(300);

            entity.HasOne(d => d.User).WithOne(p => p.CatererProfile)
                .HasForeignKey<CatererProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CatererProfiles_Users");
        });

        modelBuilder.Entity<CustomizationGroup>(entity =>
        {
            entity.HasKey(e => e.CustomizationGroupId).HasName("PK__Customiz__213B00005E234544");

            entity.HasIndex(e => e.MenuItemId, "IX_CustomizationGroups_MenuItemId");

            entity.Property(e => e.GroupName).HasMaxLength(150);
            entity.Property(e => e.MaxSelection).HasDefaultValue(1);
            entity.Property(e => e.SelectionType).HasMaxLength(20);

            entity.HasOne(d => d.MenuItem).WithMany(p => p.CustomizationGroups)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CustomizationGroups_MenuItems");
        });

        modelBuilder.Entity<CustomizationOption>(entity =>
        {
            entity.HasKey(e => e.CustomizationOptionId).HasName("PK__Customiz__4A5C0F9D08AC5083");

            entity.HasIndex(e => e.CustomizationGroupId, "IX_CustomizationOptions_CustomizationGroupId");

            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsAvailable).HasDefaultValue(true);
            entity.Property(e => e.OptionName).HasMaxLength(150);
            entity.Property(e => e.PriceChange).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.CustomizationGroup).WithMany(p => p.CustomizationOptions)
                .HasForeignKey(d => d.CustomizationGroupId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CustomizationOptions_CustomizationGroups");
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasKey(e => e.MenuItemId).HasName("PK__MenuItem__8943F722CFB65A90");

            entity.HasIndex(e => e.CatererProfileId, "IX_MenuItems_CatererProfileId");

            entity.Property(e => e.BasePrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ImagePath).HasMaxLength(300);
            entity.Property(e => e.IsAvailable).HasDefaultValue(true);
            entity.Property(e => e.MinimumOrderQuantity).HasDefaultValue(10, "DF_MenuItems_MinimumOrderQuantity");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.UpdatedAt).HasColumnType("datetime");

            entity.HasOne(d => d.CatererProfile).WithMany(p => p.MenuItems)
                .HasForeignKey(d => d.CatererProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MenuItems_CatererProfiles");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__C3905BCF4DC2EF17");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.OrderStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Pending");
            entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(50)
                .HasDefaultValue("Unpaid");
            entity.HasOne(d => d.CatererProfile).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CatererProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_CatererProfiles");
            entity.Property(e => e.RoomToken).HasMaxLength(48);
            entity.Property(e => e.TotalPrice).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.User).WithMany(p => p.Orders)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Users");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId).HasName("PK__OrderIte__57ED0681C8BB134C");

            entity.Property(e => e.CustomizationTotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.MenuItemName).HasMaxLength(150);
            entity.Property(e => e.Subtotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.MenuItem).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_MenuItems");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_Orders");
        });

        modelBuilder.Entity<OrderItemCustomization>(entity =>
        {
            entity.HasKey(e => e.OrderItemCustomizationId).HasName("PK__OrderIte__576442ABC44EE198");

            entity.Property(e => e.OptionName).HasMaxLength(150);
            entity.Property(e => e.PriceChange).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.CustomizationOption).WithMany(p => p.OrderItemCustomizations)
                .HasForeignKey(d => d.CustomizationOptionId)
                .HasConstraintName("FK_OrderItemCustomizations_CustomizationOptions");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.OrderItemCustomizations)
                .HasForeignKey(d => d.OrderItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItemCustomizations_OrderItems");
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.HasKey(e => e.RatingId).HasName("PK__Ratings__FCCDF87C3BC904A7");

            entity.HasIndex(e => new { e.UserId, e.OrderItemId }, "UQ_Ratings_User_OrderItem").IsUnique();

            entity.Property(e => e.Comment).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.CatererProfile).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.CatererProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_CatererProfiles");

            entity.HasOne(d => d.MenuItem).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_MenuItems");

            entity.HasOne(d => d.Order).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_Orders");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.OrderItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_OrderItems");

            entity.HasOne(d => d.User).WithMany(p => p.Ratings)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ratings_Users");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Roles__8AFACE1AFB92CA05");

            entity.HasIndex(e => e.Name, "UQ__Roles__737584F62A20D869").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<SystemLog>(entity =>
        {
            entity.HasKey(e => e.SystemLogId).HasName("PK__SystemLo__D0588D3CA04966DF");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EventType).HasMaxLength(100);
            entity.Property(e => e.IpAddress).HasMaxLength(100);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.UserEmail).HasMaxLength(150);

            entity.HasOne(d => d.User).WithMany(p => p.SystemLogs)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_SystemLogs_Users");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C83DC9D84");

            entity.HasIndex(e => e.RoleId, "IX_Users_RoleId");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D105345839077C").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Latitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.Longitude).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.MaxDistanceKm)
                .HasDefaultValue(25m)
                .HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(30);

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Users_Roles");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
