using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);
var postgres = builder.AddPostgres("postgres");
var rabbitmq = builder.AddRabbitMQ("rabbitmq").WithManagementPlugin();
if (builder.Configuration.GetValue("UseVolumes", true))
{
    postgres.WithDataVolume();
    rabbitmq.WithDataVolume();
}

var clinic = postgres.AddDatabase("clinic");
builder.AddProject<Projects.VeterinaryClinic_Api>("api")
    .WithUrlForEndpoint("http", url => url.DisplayText = "Swagger UI")
    .WithReference(clinic)
    .WithReference(rabbitmq)
    .WaitFor(clinic)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck("/health");

if (builder.Configuration.GetValue("StartGenerator", true))
{
    builder.AddProject<Projects.VeterinaryClinic_Generator>("generator")
        .WithReference(rabbitmq)
        .WaitFor(rabbitmq);
}

builder.Build().Run();
