using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Data;

public static class UserData
{
    public static List<User> Users { get; } = new();
    private static int _nextId = 1;

    public static void Seed()
    {
        if (Users.Count > 0)
        {
            return;
        }

        AddSeedUser("Almaz Bekele", "+251911000101", "Customer123!", "Customer");
        AddSeedUser("Fikru Tesfaye", "+251911000102", "Restaurant123!", "Restaurant");
        AddSeedUser("Selamawit Girma", "+251911000103", "Courier123!", "Courier");
        AddSeedUser("Dawit Hailu", "+251911000104", "Dawit123!", "Customer");
    }

    public static User? FindByPhone(string phone)
    {
        return Users.FirstOrDefault(user => user.Phone == phone);
    }

    public static User? FindById(int id)
    {
        return Users.FirstOrDefault(user => user.Id == id);
    }

    public static void Add(User user)
    {
        user.Id = _nextId;
        _nextId++;
        Users.Add(user);
    }

    private static void AddSeedUser(string fullName, string phone, string password, string role)
    {
        var user = new User
        {
            FullName = fullName,
            Phone = phone,
            Role = role
        };

        var passwordHasher = new PasswordHasher<User>();
        user.PasswordHash = passwordHasher.HashPassword(user, password);
        Add(user);
    }
}
