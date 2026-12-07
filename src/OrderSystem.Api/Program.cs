using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrderSystem.Data;
using OrderSystem.Data.Models;
using OrderSystem.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddLogging();
builder.Services.AddControllers();
var connectionString = NeonConnectionHelper.ResolveConnectionString(
    builder.Configuration,
    preferUnpooled: EF.IsDesignTime);
builder.Services.AddDbContext<OnlineOrderDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddSingleton<PasswordHasher<User>>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddMessaging(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins("http://localhost:5500", "http://127.0.0.1:5500", "https://ordersystem.aydinalpaktas-06.workers.dev/") // TODO: Change the link according to hosting link.
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
