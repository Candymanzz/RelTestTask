using System.Net.Sockets;
using NModbus;
using RelTestTask.Controllers;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Настройка сервисов ---
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Настройка CORS (Важно: политика должна называться одинаково здесь и в app.UseCors)
builder.Services.AddCors(options =>
{
    options.AddPolicy("SignalRCors", policy =>
    {
        policy.WithOrigins("http://localhost:3000") // Адрес твоего React приложения
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Обязательно для SignalR
    });
});

builder.Services.AddSignalR();

// --- 2. Регистрация Modbus (Если планируешь возвращать ModbusMonitorService) ---
// Рекомендуется регистрировать фабрику как Singleton
builder.Services.AddSingleton<ModbusFactory>();

// ВАЖНО: Регистрация IModbusMaster как Singleton с TcpClient внутри — плохая практика,
// так как TcpClient может "отвалиться". Лучше создавать соединение внутри BackgroundService,
// как ты делал это раньше. Поэтому регистрацию IModbusMaster здесь можно убрать.

// --- 3. Фоновые службы ---
builder.Services.AddHostedService<OpcUaMonitorService>();
// builder.Services.AddHostedService<ModbusMonitorService>();

var app = builder.Build();

// --- 4. Настройка Middleware (Порядок важен!) ---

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

// Порядок вызова Middleware критичен для SignalR:
app.UseRouting();

// CORS должен быть строго МЕЖДУ UseRouting и UseEndpoints (или MapHub)
app.UseCors("SignalRCors"); 

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Маппим хаб. Убедись, что в React URL совпадает: "http://localhost:XXXX/modbusHub"
app.MapHub<ModbusHub>("/modbusHub");

app.Run();