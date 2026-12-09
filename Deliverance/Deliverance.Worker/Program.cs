using Deliverance.Services.Configuration;
using Deliverance.Services.Database;
using Deliverance.Services.Messaging;
using Deliverance.Worker;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;

Env.NoClobber().TraversePath().Load();
var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetRequired("DB_CONNECTION_STRING");
var rabbitMqSettings = RabbitMqSettings.Load(builder.Configuration);
var smtpSettings = SmtpSettings.Load(builder.Configuration);

builder.Services.AddDbContext<DeliveranceDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSingleton(sp => new RabbitMqConnectionProvider(rabbitMqSettings, "Deliverance.Worker",
    sp.GetRequiredService<ILoggerFactory>().CreateLogger("RabbitMQ")));
builder.Services.AddSingleton(smtpSettings);
builder.Services.AddHostedService<ReportStatisticsConsumer>();
builder.Services.AddHostedService<EmailConsumer>();

var host = builder.Build();
await host.RunAsync();
