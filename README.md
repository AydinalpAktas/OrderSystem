# Order System
This project simulates an order system with the asynchronous order, payment, and stock management.

## Features:
- The system allows a user to create orders and see their orders.
- The system allows a user to manage their orders.
- The system allows an admin to update their products.
- The system allows an admin to update their product stock.

## Tech Stack:
- The project uses plain HTML, CSS, and JS for frontend.
- The project uses REST as API type.
- The project uses RabbitMQ to handle asynchronous processes.
- The project uses Entity Framework Core for ORM.
- The project uses SQL Server for database.
- The project uses Cloudflare Pages for hosting.
- The project uses C# with framework .NET 8 Web API for backend.

## Installation & Usage:
Run ``dotnet build`` in the OrderSystem folder after that run ``docker compose`` in the same directory.

### Migrations
Install dotnet tool for migration commands.
```bash
dotnet ef migrations add InitialCreate --project src/OrderSystem.Data --startup-project src/OrderSystem.Api
dotnet ef database update --project src/OrderSystem.Data --startup-project src/OrderSystem.Api
```