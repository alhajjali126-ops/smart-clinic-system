# Smart Clinic System

A medical clinic management system that covers patients, doctors, appointments, medical records, prescriptions, payments, insurance, queueing and audit logs. Built as a team project.

## Tech Stack
C# / .NET 10, ASP.NET Core Web API, Entity Framework Core, SQL Server, SignalR, JWT, BCrypt, FluentValidation, AutoMapper, Serilog, Swagger, HTML/CSS/JavaScript.

## Architecture
- `src/MedicalClinic.Core`: entities, enums and interfaces.
- `src/MedicalClinic.Infrastructure`: DbContext, migrations, repositories, Unit of Work and services.
- `src/MedicalClinic.Api`: controllers, DTOs, business services, middleware, SignalR hub and the web UI (`wwwroot`).

## Getting Started
Requirements: .NET 10 SDK and SQL Server Express.

1. Adjust the connection string and set your own `Jwt:Key` (32+ characters) in `appsettings.json`.
2. Run `dotnet run --project src/MedicalClinic.Api`. Migrations are applied on startup.
3. Open the URL shown in the terminal. Swagger UI documents the API.

The seeded accounts and passwords are for local demos only.