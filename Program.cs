
using System.Net;
using System.Net.Sockets;
using FluentModbus;
using NModbus;
using Opc.Ua;
using Opc.Ua.Client;
using RelTestTask.Controllers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
  options.AddPolicy("SignalRCors", policy =>
  {
    policy.WithOrigins("http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
  });
});

builder.Services.AddSignalR();

builder.Services.AddSingleton<IModbusMaster>(sp =>
{
  var tcpClient = new TcpClient();
  var factory = new ModbusFactory();
  return factory.CreateMaster(tcpClient);
});

builder.Services.AddHostedService<OpcUaMonitorService>();
builder.Services.AddHostedService<ModbusMonitorService>();
builder.Services.AddSingleton<ModbusFactory>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
  app.UseSwagger();
  app.UseSwaggerUI();
}
else
{
  app.UseExceptionHandler("/Home/Error");
  app.UseHsts();
}

app.UseRouting();

app.UseCors("SignalRCors");

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<ModbusHub>("/modbusHub");

app.Run();