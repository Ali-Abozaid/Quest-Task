using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TransactionsService.Application.Interfaces;
using TransactionsService.Domain.Interfaces;
using TransactionsService.Infrastructure.Messaging;
using TransactionsService.Infrastructure.Outbox;
using TransactionsService.Infrastructure.Persistence;
using TransactionsService.Infrastructure.Persistence.Repositories;

namespace TransactionsService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // PostgreSQL + EF Core
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        // Repositories
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // MassTransit + RabbitMQ
        services.AddMassTransit(x =>
        {
            x.AddConsumer<PaymentConfirmedConsumer>();
            x.AddConsumer<PaymentFailedConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(configuration["RabbitMQ:Host"] ?? "localhost",
                    configuration["RabbitMQ:VirtualHost"] ?? "/",
                    h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });

                // Configure retry policy
                cfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: 3,
                    minInterval: TimeSpan.FromSeconds(1),
                    maxInterval: TimeSpan.FromSeconds(30),
                    intervalDelta: TimeSpan.FromSeconds(2)));

                // Dead-letter queue configuration
                cfg.ReceiveEndpoint("transactions-payment-confirmed", e =>
                {
                    e.ConfigureConsumer<PaymentConfirmedConsumer>(context);
                    e.UseMessageRetry(r => r.Exponential(3,
                        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });

                cfg.ReceiveEndpoint("transactions-payment-failed", e =>
                {
                    e.ConfigureConsumer<PaymentFailedConsumer>(context);
                    e.UseMessageRetry(r => r.Exponential(3,
                        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });

                cfg.ConfigureEndpoints(context);
            });
        });

        // Outbox background processor
        services.AddHostedService<OutboxProcessor>();

        return services;
    }
}
