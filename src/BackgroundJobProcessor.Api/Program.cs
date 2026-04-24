using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;
using BackgroundJobProcessor.Infrastructure.Handlers;
using BackgroundJobProcessor.Infrastructure.Messaging;
using BackgroundJobProcessor.Infrastructure.Repositories;
using BackgroundJobProcessor.Infrastructure.Settings;
using BackgroundJobProcessor.Infrastructure.Workers;
using MongoDB.Driver;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Options
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMQ"));

var mongoSettings = builder.Configuration.GetSection("MongoDB").Get<MongoDbSettings>()!;
var rabbitSettings = builder.Configuration.GetSection("RabbitMQ").Get<RabbitMqSettings>()!;

// MongoDB
var mongoClient = new MongoClient(mongoSettings.ConnectionString);
builder.Services.AddSingleton<IMongoClient>(mongoClient);

var collection = mongoClient
    .GetDatabase(mongoSettings.DatabaseName)
    .GetCollection<Job>(mongoSettings.JobsCollectionName);

var indexKeys = Builders<Job>.IndexKeys
    .Ascending(j => j.Status)
    .Descending(j => j.Priority)
    .Ascending(j => j.ScheduledAt);
await collection.Indexes.CreateOneAsync(new CreateIndexModel<Job>(indexKeys));

builder.Services.AddSingleton(collection);
builder.Services.AddScoped<IJobRepository, JobRepository>();

// Job handlers
builder.Services.AddSingleton<IJobHandler, EmailJobHandler>();
builder.Services.AddSingleton<IJobHandler, ReportJobHandler>();
builder.Services.AddSingleton<IJobHandler, DataSyncJobHandler>();

// RabbitMQ
var factory = new ConnectionFactory
{
    HostName = rabbitSettings.Host,
    Port = rabbitSettings.Port,
    UserName = rabbitSettings.Username,
    Password = rabbitSettings.Password
};

var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();
await RabbitMqTopology.SetupTopologyAsync(channel);

builder.Services.AddSingleton(connection);
builder.Services.AddSingleton(channel);
builder.Services.AddSingleton<RabbitMqPublisher>();

// Worker
builder.Services.AddHostedService<JobWorkerService>();

var app = builder.Build();

app.MapControllers();

await app.RunAsync();
