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

    public virtual DbSet<CatererBlockedDate> CatererBlockedDates { get; set; }

    public virtual DbSet<CatererNotification> CatererNotifications { get; set; }

    public virtual DbSet<CatererProfile> CatererProfiles { get; set; }

    public virtual DbSet<CustomizationGroup> CustomizationGroups { get; set; }

    public virtual DbSet<CustomizationOption> CustomizationOptions { get; set; }

    public virtual DbSet<MenuItem> MenuItems { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<OrderItemCustomization> OrderItemCustomizations { get; set; }

    public virtual DbSet<OrderStatusChange> OrderStatusChanges { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<PaymentNotice> PaymentNotices { get; set; }

    public virtual DbSet<Rating> Ratings { get; set; }

    public virtual DbSet<Refund> Refunds { get; set; }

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

        modelBuilder.Entity<CatererBlockedDate>(entity =>
        {
            entity.HasKey(e => new { e.CatererProfileId, e.Date });
            entity.HasOne<CatererProfile>().WithMany(p => p.BlockedDates).HasForeignKey(e => e.CatererProfileId);
        });

        modelBuilder.Entity<CatererNotification>(entity =>
        {
            entity.HasKey(e => e.CatererNotificationId);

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
            entity.HasKey(e => e.CatererProfileId);

            entity.ToTable(t => t.HasCheckConstraint("CK_CatererProfiles_Booking", "[MaxEventsPerDay] >= 1 AND [LeadTimeDays] >= 0"));

            entity.HasIndex(e => e.UserId, "UQ_CatererProfiles_UserId").IsUnique();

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
            entity.HasKey(e => e.CustomizationGroupId);

            entity.ToTable(t => t.HasCheckConstraint("CK_CustomizationGroups_Selection",
                "[SelectionType] IN ('Single', 'Multiple') AND [MinSelection] >= 0 AND [MaxSelection] >= 1 AND [MinSelection] <= [MaxSelection]"));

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
            entity.HasKey(e => e.CustomizationOptionId);

            entity.ToTable(t => t.HasCheckConstraint("CK_CustomizationOptions_PriceChange", "[PriceChange] >= 0"));

            entity.HasIndex(e => e.CustomizationGroupId, "IX_CustomizationOptions_CustomizationGroupId");

            entity.PrimitiveCollection(e => e.Allergens).ElementType(e => e.HasConversion<string>());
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
            entity.HasKey(e => e.MenuItemId);

            entity.ToTable(t => t.HasCheckConstraint("CK_MenuItems_Price", "[BasePrice] > 0 AND [MinimumOrderQuantity] >= 1"));

            entity.HasIndex(e => e.CatererProfileId, "IX_MenuItems_CatererProfileId");

            entity.Property(e => e.BasePrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasMaxLength(1000);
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
            entity.HasKey(e => e.OrderId);

            entity.ToTable(t => t.HasCheckConstraint("CK_Orders_TotalPrice", "[TotalPrice] >= 0"));

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getutcdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.OrderStatus)
                .HasConversion<string>()
                .HasMaxLength(50);
            entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            entity.Property(e => e.PaymentStatus)
                .HasConversion<string>()
                .HasMaxLength(50);
            entity.HasIndex(e => new { e.CatererProfileId, e.EventAt }, "IX_Orders_CatererProfileId_EventAt");
            entity.Property(e => e.EventAt).HasColumnType("datetime");
            entity.Property(e => e.EventDistrict).HasMaxLength(50);
            entity.Property(e => e.EventAddress).HasMaxLength(300);
            entity.Property(e => e.ContactName).HasMaxLength(150);
            entity.Property(e => e.ContactPhone).HasMaxLength(30);
            entity.Property(e => e.EventNotes).HasMaxLength(1000);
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

            entity.HasOne(d => d.Payment).WithMany(p => p.Orders)
                .HasForeignKey(d => d.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId);

            entity.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Amounts", "[Quantity] >= 1 AND [UnitPrice] >= 0 AND [Subtotal] >= 0"));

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
            entity.HasKey(e => e.OrderItemCustomizationId);

            entity.PrimitiveCollection(e => e.Allergens).ElementType(e => e.HasConversion<string>());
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

        modelBuilder.Entity<OrderStatusChange>(entity =>
        {
            entity.Property(e => e.FromStatus).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.ToStatus).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.ChangedAt).HasColumnType("datetime");
            entity.Property(e => e.Reason).HasMaxLength(500);

            entity.HasOne(d => d.Order).WithMany(p => p.StatusChanges)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.ChangedByUser).WithMany()
                .HasForeignKey(d => d.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0"));

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CreatedAt).HasColumnType("datetime");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.PaidAt).HasColumnType("datetime");
        });

        modelBuilder.Entity<PaymentNotice>(entity =>
        {
            entity.Property(e => e.PaymentNoticeId).HasMaxLength(100);
            entity.Property(e => e.Type).HasMaxLength(50);
            entity.Property(e => e.ReceivedAt).HasColumnType("datetime");

            entity.HasOne<Payment>().WithMany(p => p.Notices)
                .HasForeignKey(e => e.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // At most one refund per order, so the database itself refuses to pay the same order back twice.
        modelBuilder.Entity<Refund>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0"));

            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.RequestedAt).HasColumnType("datetime");
            entity.Property(e => e.CompletedAt).HasColumnType("datetime");

            entity.HasOne(d => d.Order).WithOne(p => p.Refund)
                .HasForeignKey<Refund>(d => d.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.HasKey(e => e.RatingId);

            entity.ToTable(t => t.HasCheckConstraint("CK_Ratings_Stars",
                "[MenuRating] BETWEEN 1 AND 5 AND [CatererRating] BETWEEN 1 AND 5"));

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
            entity.HasKey(e => e.RoleId);

            entity.HasIndex(e => e.Name, "UQ_Roles_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<SystemLog>(entity =>
        {
            entity.HasKey(e => e.SystemLogId);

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
            entity.HasKey(e => e.UserId);

            entity.HasIndex(e => e.RoleId, "IX_Users_RoleId");

            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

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
                .HasDefaultValue(50m)
                .HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.SecurityStamp).HasDefaultValueSql("(newid())");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Users_Roles");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
