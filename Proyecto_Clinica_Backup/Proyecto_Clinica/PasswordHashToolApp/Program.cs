
using System;
using System.Text;

// Request a password without displaying the characters.
Console.Write("Escribe una contraseña nueva (mínimo 12 caracteres): ");

var passwordBuilder = new StringBuilder();

while (true)
{
    var key = Console.ReadKey(intercept: true);

    if (key.Key == ConsoleKey.Enter)
        break;

    if (key.Key == ConsoleKey.Backspace)
    {
        if (passwordBuilder.Length > 0)
            passwordBuilder.Length--;

        continue;
    }

    if (!char.IsControl(key.KeyChar))
        passwordBuilder.Append(key.KeyChar);
}

Console.WriteLine();

string password = passwordBuilder.ToString();

// Validate the password length.
if (password.Length < 12)
{
    Console.WriteLine("La contraseña debe tener al menos 12 caracteres.");
    return;
}

// Generate a secure BCrypt hash.
string hash = BCrypt.Net.BCrypt.HashPassword(password);

Console.WriteLine("Hash generado correctamente:");
Console.WriteLine(hash);

Console.WriteLine("\nCopia el hash para actualizar el usuario administrador.");
