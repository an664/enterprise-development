using VeterinaryClinic.Generator;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<AppointmentGenerator>();
await builder.Build().RunAsync();
