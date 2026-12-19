# MiniStackOverflow

A .NET 10 ASP.NET Core MVC Q&A community with MySQL persistence, session-based authentication, question and answer workflows, voting, comments, search and filtering, public profiles, reputation, view counts, and role-based admin moderation.

## Requirements

- .NET 10 SDK
- MySQL Server

## Run locally

1. Clone the repository and open `MiniStackOverflow.csproj` in Visual Studio or use the .NET CLI.
2. Create a local `appsettings.json` based on `appsettings.example.json` and set your MySQL connection string. The local settings file is intentionally ignored by Git.
3. Create the `MiniStackDb` database in MySQL.
4. From the project directory, apply the existing EF Core migrations with `dotnet ef database update` (install the EF Core CLI tool if needed).
5. Run the application with Visual Studio or `dotnet run`.

Do not commit passwords or other local credentials. The example configuration uses placeholder credentials only.
