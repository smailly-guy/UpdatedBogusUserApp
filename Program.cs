using System;
using System.Diagnostics;
using Bogus;
using Microsoft.Data.Sqlite;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        using var connection = new SqliteConnection("Data Source=users.db");
        connection.Open();

        // Створюємо таблицю, якщо її ще немає
        var createTableCmd = connection.CreateCommand();
        createTableCmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL,
                Email TEXT NOT NULL,
                Phone TEXT NOT NULL
            )";
        createTableCmd.ExecuteNonQuery();

        while (true)
        {
            Console.WriteLine("\n=== МЕНЮ ===");
            Console.WriteLine("1. Додати користувачів (Bogus)");
            Console.WriteLine("2. Редагувати користувача за ID");
            Console.WriteLine("3. Видалити користувача за ID");
            Console.WriteLine("4. Вихід");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();

            if (choice == "1")
            {
                AddUsers(connection);
            }
            else if (choice == "2")
            {
                EditUser(connection);
            }
            else if (choice == "3")
            {
                DeleteUser(connection);
            }
            else if (choice == "4")
            {
                break;
            }
        }
    }

    static void AddUsers(SqliteConnection connection)
    {
        Console.Write("Введіть кількість користувачів для генерації: ");
        if (!int.TryParse(Console.ReadLine(), out int count) || count <= 0)
        {
            Console.WriteLine("Некоректне число.");
            return;
        }

        var stopwatch = Stopwatch.StartNew();

        var faker = new Faker<User>("uk")
            .RuleFor(u => u.FullName, f => f.Name.FullName())
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.Phone, f => f.Phone.PhoneNumber("+38 (0##) ###-##-##"));

        var users = faker.Generate(count);

        using (var transaction = connection.BeginTransaction())
        {
            var insertCmd = connection.CreateCommand();
            insertCmd.CommandText = "INSERT INTO Users (FullName, Email, Phone) VALUES ($name, $email, $phone)";

            var nameParam = insertCmd.CreateParameter();
            nameParam.ParameterName = "$name";
            insertCmd.Parameters.Add(nameParam);

            var emailParam = insertCmd.CreateParameter();
            emailParam.ParameterName = "$email";
            insertCmd.Parameters.Add(emailParam);

            var phoneParam = insertCmd.CreateParameter();
            phoneParam.ParameterName = "$phone";
            insertCmd.Parameters.Add(phoneParam);

            foreach (var user in users)
            {
                nameParam.Value = user.FullName;
                emailParam.Value = user.Email;
                phoneParam.Value = user.Phone;
                insertCmd.ExecuteNonQuery();
            }

            transaction.Commit();
        }

        stopwatch.Stop();
        Console.WriteLine($"✅ Додано {count} користувачів за {stopwatch.ElapsedMilliseconds} мс.");
    }

    static void EditUser(SqliteConnection connection)
    {
        Console.Write("Введіть ID користувача для редагування: ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        // Отримуємо поточного користувача
        var selectCmd = connection.CreateCommand();
        selectCmd.CommandText = "SELECT Id, FullName, Email, Phone FROM Users WHERE Id = $id";
        selectCmd.Parameters.AddWithValue("$id", id);

        using var reader = selectCmd.ExecuteReader();
        if (!reader.Read())
        {
            Console.WriteLine("Користувача з таким ID не знайдено.");
            return;
        }

        var currentName = reader.GetString(1);
        var currentEmail = reader.GetString(2);
        var currentPhone = reader.GetString(3);

        Console.WriteLine($"Поточне ім'я: {currentName}");
        Console.Write("Нове ім'я (Enter - залишити): ");
        string newName = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(newName)) newName = currentName;

        Console.WriteLine($"Поточний email: {currentEmail}");
        Console.Write("Новий email (Enter - залишити): ");
        string newEmail = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(newEmail)) newEmail = currentEmail;

        Console.WriteLine($"Поточний телефон: {currentPhone}");
        Console.Write("Новий телефон (Enter - залишити): ");
        string newPhone = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(newPhone)) newPhone = currentPhone;

        var updateCmd = connection.CreateCommand();
        updateCmd.CommandText = @"UPDATE Users SET FullName = $name, Email = $email, Phone = $phone WHERE Id = $id";
        updateCmd.Parameters.AddWithValue("$name", newName);
        updateCmd.Parameters.AddWithValue("$email", newEmail);
        updateCmd.Parameters.AddWithValue("$phone", newPhone);
        updateCmd.Parameters.AddWithValue("$id", id);

        int rows = updateCmd.ExecuteNonQuery();
        Console.WriteLine(rows > 0 ? "✅ Користувача оновлено!" : "❌ Помилка оновлення.");
    }

    static void DeleteUser(SqliteConnection connection)
    {
        Console.Write("Введіть ID користувача для видалення: ");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        var deleteCmd = connection.CreateCommand();
        deleteCmd.CommandText = "DELETE FROM Users WHERE Id = $id";
        deleteCmd.Parameters.AddWithValue("$id", id);

        int rows = deleteCmd.ExecuteNonQuery();
        Console.WriteLine(rows > 0 ? "✅ Користувача видалено!" : "❌ Користувача не знайдено.");
    }
}

public class User
{
    public string FullName { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
}
