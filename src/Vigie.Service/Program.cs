using Vigie.Service;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Vigie";
});
builder.Services.AddHostedService<ServiceVigie>();

var host = builder.Build();
host.Run();
