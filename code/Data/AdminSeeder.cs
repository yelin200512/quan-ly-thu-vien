using MyDotnetProject.Models.User;

namespace MyDotnetProject.Data;

public static class AdminSeeder
{
    public const string DefaultEmail = "admin@gmail.com";
    public const string DefaultPassword = "Admin@123456";
    public const string DefaultName = "Administrator";

    /// <summary>
    /// dotnet run -- seed-admin [email] [password] [name]
    /// Tạo tài khoản admin nếu chưa có; nếu email đã tồn tại thì đảm bảo role = admin và is_active = true
    /// (chỉ đổi mật khẩu khi truyền password tường minh).
    /// </summary>
    public static int Run(AppDbContext context, string[] args)
    {
        var email = args.ElementAtOrDefault(0) ?? DefaultEmail;
        var passwordGiven = args.Length > 1;
        var password = args.ElementAtOrDefault(1) ?? DefaultPassword;
        var name = args.ElementAtOrDefault(2) ?? DefaultName;

        if (password.Length < 6)
        {
            Console.Error.WriteLine("Mật khẩu tối thiểu 6 ký tự.");
            return 1;
        }

        var user = context.Users.FirstOrDefault(u => u.email == email);

        if (user == null)
        {
            context.Users.Add(new Users
            {
                name = name,
                email = email,
                password = BCrypt.Net.BCrypt.HashPassword(password),
                role = "admin",
                is_active = true,
            });
            context.SaveChanges();

            Console.WriteLine($"Đã tạo tài khoản admin: {email}");
            if (!passwordGiven)
            {
                Console.WriteLine($"Mật khẩu mặc định: {DefaultPassword} (hãy đổi sau khi đăng nhập).");
            }
            return 0;
        }

        user.role = "admin";
        user.is_active = true;
        user.updated_at = DateTime.UtcNow;
        if (passwordGiven)
        {
            user.password = BCrypt.Net.BCrypt.HashPassword(password);
        }
        context.SaveChanges();

        Console.WriteLine($"Tài khoản '{email}' đã tồn tại, đã đảm bảo role = admin" +
            (passwordGiven ? " và cập nhật mật khẩu." : "."));
        return 0;
    }
}
