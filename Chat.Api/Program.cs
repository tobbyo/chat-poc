using Chat.Api.Endpoints;
using Chat.Api.Services;
using Chat.Core.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//builder.Services.AddControllers();
builder.Services.AddProblemDetails();

//builder.Services.AddExceptionHandler<();

builder.Services.AddSingleton<IOpenAiService, OpenAiService>();
builder.Services.AddHttpClient<IEmbeddingService, EmbeddingService>();
builder.Services.AddHttpClient<SearchService>();

var app = builder.Build();

app.UseHttpsRedirection();

//app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseAuthorization();

app.MapChatbot();
//app.MapControllers();

app.Run();
