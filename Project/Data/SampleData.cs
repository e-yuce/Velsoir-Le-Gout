using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;

namespace Project.Data
{
    /// <summary>
    /// Invented accounts, packages and reviews for a demo database.
    /// The passwords are public, so never add this to a real one.
    /// </summary>
    public static class SampleData
    {
        public const string AdminEmail = "admin@velsoir.com";
        public const string AdminPassword = "admin123";
        public const string CustomerEmail = "user@velsoir.com";
        public const string CustomerPassword = "user123";
        public const string CatererEmail = "azureplate@velsoir.com";
        public const string CatererPassword = "caterer123";

        private const string Home = "Kızılay, Çankaya, Ankara, Türkiye";

        /// <summary>Does nothing when the database already has accounts. Adds everything or nothing.</summary>
        public static async Task AddAsync(VelsoirLeGoutContext db)
        {
            if (await db.Roles.AnyAsync())
            {
                return;
            }

            await using var transaction = await db.Database.BeginTransactionAsync();

            DateTime now = DateTime.UtcNow;
            var adminRole = new Role { Name = "Admin" };
            var catererRole = new Role { Name = "Caterer" };
            var userRole = new Role { Name = "User" };

            db.Users.Add(NewUser("Admin User", AdminEmail, AdminPassword, adminRole, now));
            var customer = NewUser("Test Customer", CustomerEmail, CustomerPassword, userRole, now);
            db.Users.Add(customer);

            var caterers = Read().Select(c => (Source: c, Profile: NewCaterer(c, catererRole, now))).ToList();
            db.CatererProfiles.AddRange(caterers.Select(c => c.Profile));

            // Prices are worked out from option ids, so the packages have to be saved before the orders.
            await db.SaveChangesAsync();

            var reviewers = new Dictionary<string, User>();
            int number = 0;

            foreach (var (source, profile) in caterers)
            {
                foreach (var review in source.Reviews)
                {
                    if (!reviewers.TryGetValue(review.By, out var reviewer))
                    {
                        string email = review.By.ToLowerInvariant().Replace(' ', '.') + "@velsoir-demo.com";
                        reviewer = NewUser(review.By, email, CustomerPassword, userRole, now.AddDays(-120));
                        reviewers.Add(review.By, reviewer);
                    }

                    // Spread over the last 80 days instead of all at once.
                    DateTime ordered = now.AddDays(-3 - number * 7 % 80).AddHours(-number % 9);
                    db.Ratings.Add(NewReview(review, reviewer, profile, ordered));
                    number++;
                }
            }

            db.Orders.AddRange(NewOrdersInProgress(customer, caterers.Single(c => c.Source.Email == CatererEmail).Profile));

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        private static List<Caterer> Read()
        {
            using var file = typeof(SampleData).Assembly.GetManifestResourceStream("sample-data.json")!;
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
            return JsonSerializer.Deserialize<Source>(file, options)!.Caterers;
        }

        private static User NewUser(string name, string email, string password, Role role, DateTime createdAt)
        {
            var user = new User
            {
                FullName = name,
                Email = email,
                Role = role,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = createdAt,
                Phone = "05000000000",
                Address = Home,
                Latitude = 39.9208m,
                Longitude = 32.8541m,
                MaxDistanceKm = 100
            };

            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
            return user;
        }

        private static CatererProfile NewCaterer(Caterer source, Role role, DateTime now)
        {
            var user = NewUser(source.Brand, source.Email, CatererPassword, role, now);
            user.Phone = source.Phone;
            user.Address = source.Address;
            user.Latitude = source.Latitude;
            user.Longitude = source.Longitude;

            var package = source.Package;

            return new CatererProfile
            {
                User = user,
                BrandName = source.Brand,
                Description = source.Description,
                Address = source.Address,
                Latitude = source.Latitude,
                Longitude = source.Longitude,
                ProfileImagePath = source.Logo,
                IsApproved = true,
                MenuItems =
                [
                    new MenuItem
                    {
                        Name = package.Name,
                        Description = package.Description,
                        BasePrice = package.PricePerGuest,
                        MinimumOrderQuantity = package.MinimumGuests,
                        ImagePath = source.Logo,
                        IsAvailable = true,
                        CreatedAt = now,
                        CustomizationGroups =
                        [
                            NewGroup(1, "Starter Selection", package.Starters, max: 3, appliesToAllGuests: false),
                            NewGroup(2, "Main Course Selection", package.Mains, max: 3, appliesToAllGuests: false),
                            NewGroup(3, "Side Dish Selection", package.Sides, max: 3, appliesToAllGuests: true),
                            NewGroup(4, "Dessert Selection", package.Desserts, max: 3, appliesToAllGuests: false),
                            NewGroup(5, "Drink Package", package.Drinks, max: 1, appliesToAllGuests: true),
                            NewGroup(6, "Service Style", package.Services, max: 1, appliesToAllGuests: true)
                        ]
                    }
                ]
            };
        }

        private static CustomizationGroup NewGroup(int order, string name, List<Option> options, int max, bool appliesToAllGuests) =>
            new()
            {
                GroupName = name,
                SelectionType = max == 1 ? "Single" : "Multiple",
                IsRequired = true,
                MinSelection = 1,
                MaxSelection = max,
                AppliesToAllGuests = appliesToAllGuests,
                DisplayOrder = order,
                CustomizationOptions = options.Select((option, i) => new CustomizationOption
                {
                    OptionName = option.Name,
                    Description = option.Description,
                    PriceChange = option.Price,
                    Allergens = option.Allergens,
                    IsDefault = i == 0,
                    IsAvailable = true,
                    DisplayOrder = i + 1
                }).ToList()
            };

        /// <summary>One order at each interesting stage, so every button has something to act on.</summary>
        private static List<Order> NewOrdersInProgress(User customer, CatererProfile caterer)
        {
            DateOnly today = Istanbul.Today(TimeProvider.System);
            DateTime At(int day, int hour) => Istanbul.ToUtc(today.AddDays(day), new TimeOnly(hour, 0));

            Order Booked(int orderedDay, int eventDay, params (OrderStatus To, int Day, User By, string? Reason)[] steps)
            {
                var order = NewOrder(customer, caterer, At(orderedDay, 10), At(eventDay, 19));
                order.OrderStatus = OrderStatus.AwaitingPayment;
                order.StatusChanges.Add(new OrderStatusChange
                {
                    ToStatus = OrderStatus.AwaitingPayment, ChangedByUser = customer, ChangedAt = order.CreatedAt
                });

                foreach (var (to, day, by, reason) in steps.Prepend((OrderStatus.AwaitingCaterer, orderedDay, customer, null)))
                {
                    order.StatusChanges.Add(new OrderStatusChange
                    {
                        FromStatus = order.OrderStatus,
                        ToStatus = to,
                        ChangedByUser = by,
                        ChangedAt = day == orderedDay ? order.CreatedAt : At(day, 21),
                        Reason = reason
                    });
                    order.OrderStatus = to;
                }

                return order;
            }

            var declined = Booked(-12, 8, (OrderStatus.Declined, -11, caterer.User, "We are fully staffed at another event that evening."));
            declined.PaymentStatus = PaymentStatus.Refunded;
            declined.Refund = new Refund { Amount = declined.TotalPrice, RequestedAt = At(-11, 21), CompletedAt = At(-11, 21) };

            var waiting = Booked(-1, 21);
            waiting.CatererNotifications.Add(new CatererNotification
            {
                CatererProfile = caterer,
                SenderUser = customer,
                NotificationType = "OrderPlaced",
                Title = "New order",
                Message = "You have a new order.",
                CreatedAt = waiting.CreatedAt
            });

            return
            [
                declined,
                Booked(-20, -2,
                    (OrderStatus.Confirmed, -19, caterer.User, null),
                    (OrderStatus.Preparing, -3, caterer.User, null),
                    (OrderStatus.Delivered, -2, caterer.User, null)),
                Booked(-6, 14, (OrderStatus.Confirmed, -5, caterer.User, null)),
                waiting
            ];
        }

        private static Rating NewReview(Review review, User reviewer, CatererProfile caterer, DateTime orderedAt)
        {
            var order = NewOrder(reviewer, caterer, orderedAt, orderedAt.AddDays(1));

            return new Rating
            {
                User = reviewer,
                CatererProfile = caterer,
                MenuItem = caterer.MenuItems.Single(),
                OrderItem = order.OrderItems.Single(),
                Order = order,
                MenuRating = review.Menu,
                CatererRating = review.Caterer,
                Comment = review.Comment,
                CreatedAt = orderedAt.AddDays(2)
            };
        }

        /// <summary>The caterer's package with its default options, completed and paid.</summary>
        private static Order NewOrder(User customer, CatererProfile caterer, DateTime orderedAt, DateTime eventAt)
        {
            var menu = caterer.MenuItems.Single();
            int guests = menu.MinimumOrderQuantity;
            var line = PackagePricing.Price(menu, guests, menu.CustomizationGroups
                .SelectMany(g => g.CustomizationOptions)
                .Where(o => o.IsDefault)
                .ToDictionary(o => o.CustomizationOptionId, _ => guests));

            var item = new OrderItem
            {
                MenuItem = menu,
                MenuItemName = menu.Name,
                Quantity = guests,
                UnitPrice = line.UnitPrice,
                CustomizationTotal = line.CustomizationTotal,
                Subtotal = line.Subtotal,
                OrderItemCustomizations = line.SelectedOptionDetails.Select(option => new OrderItemCustomization
                {
                    CustomizationOptionId = option.CustomizationOptionId,
                    OptionName = option.OptionName,
                    Allergens = option.Allergens,
                    PriceChange = option.PriceChange,
                    Quantity = option.Quantity
                }).ToList()
            };

            return new Order
            {
                User = customer,
                CatererProfile = caterer,
                TotalPrice = line.Subtotal,
                OrderStatus = OrderStatus.Completed,
                PaymentStatus = PaymentStatus.Paid,
                PaymentMethod = "Demo (no real payment)",
                Payment = new Payment
                {
                    Amount = line.Subtotal,
                    CreatedAt = orderedAt,
                    ExpiresAt = orderedAt + PaymentService.TimeToPay,
                    PaidAt = orderedAt
                },
                CreatedAt = orderedAt,
                EventAt = eventAt,
                EventDistrict = "Çankaya",
                EventAddress = "Kızılay Mahallesi, Örnek Sokak 1",
                ContactName = customer.FullName,
                ContactPhone = "05000000000",
                OrderItems = [item]
            };
        }

        private record Source(List<Caterer> Caterers);

        private record Caterer(
            string Brand, string Email, string Phone, string Description, string Address,
            decimal Latitude, decimal Longitude, string Logo, Package Package, List<Review> Reviews);

        private record Package(
            string Name, string Description, decimal PricePerGuest, int MinimumGuests,
            List<Option> Starters, List<Option> Mains, List<Option> Sides,
            List<Option> Desserts, List<Option> Drinks, List<Option> Services);

        private record Option(string Name, decimal Price, string? Description, List<Allergen>? Allergens);

        private record Review(string By, int Menu, int Caterer, string Comment);
    }
}
