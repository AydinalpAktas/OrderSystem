# Order System
This project simulates an order system with the asynchronous order, payment, and stock management.
This project is a homework - the database holds the values directly as given. DO NOT enter any sensitive or personal information

## Features:
- The system allows a user to create orders and see their orders.
- The system allows a user to manage their orders.
- The system allows an admin to update products.
- The system allows an admin to add product to stock.

## Tech Stack:
- The project uses plain HTML, CSS, and JS for frontend.
- The project uses REST as API type.
- The project uses RabbitMQ to handle asynchronous processes.
- The project uses Entity Framework Core for ORM.
- The project uses PostGreSQL for database.
- The project uses C# with framework .NET 8 Web API for backend.

## Deployment:
- The project uses Cloudflare Pages for deploying the frontend.
- The project uses Render (Docker) for deploying the API and Consumers.
- The project uses CloudAMQP for deploying the RabbitMQ.
- The project uses Neon for deploying the database.

## Installation & Usage:
Run ``dotnet build`` in the OrderSystem folder after that run ``docker compose up -d`` in the same directory.

### Migrations
Install dotnet tool for migration commands.
```bash
dotnet ef migrations add InitialCreate --project src/OrderSystem.Data --startup-project src/OrderSystem.Api
dotnet ef database update --project src/OrderSystem.Data --startup-project src/OrderSystem.Api
```
#### Note
Do NOT open the html files by double clicking on them. Instead, serve them using a local server. You can use Live Server by Ritwick Dey extension in VS Code. Opening the files by double clicking on them will cause CORS errors.