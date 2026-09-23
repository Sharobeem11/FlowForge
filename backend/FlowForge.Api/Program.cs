using System.ComponentModel.DataAnnotations;
using FlowForge.Api.Data;
using FlowForge.Api.Models;
using FlowForge.Api.Dtos;
using FlowForge.Api.Services;
using FlowForge.Api.Workers;
using StackExchange.Redis;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;

Env.Load("../../.env");

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter());
});

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(
        builder.Configuration.GetConnectionString("Redis")!
    )
);

builder.Services.AddSingleton<ExecutionQueue>();
builder.Services.AddHostedService<ExecutionWorker>();
builder.Services.AddSingleton<IGeminiClassificationService, GeminiClassificationService>();

var app = builder.Build();

app.UseCors("Frontend");

app.MapGet("/", () => {
    return "FlowForge API is running!";
});

app.MapGet("/workflows", async (AppDbContext db) => {
    var workflows = await db.Workflows.ToListAsync();
    
    var response = workflows.Select(workflow => new WorkflowResponse
    {
        Id = workflow.Id,
        Name = workflow.Name,
        Description = workflow.Description,
        Status = workflow.Status,
        CreatedAt = workflow.CreatedAt
    });

    return Results.Ok(response);
});

app.MapGet("/workflows/{id}", async (Guid id, AppDbContext db) => {
    var workflow = await db.Workflows.FindAsync(id);
    if (workflow is null)
    {
        return Results.NotFound();
    }

    var response = new WorkflowResponse
    {
        Id = workflow.Id,
        Name = workflow.Name,
        Description = workflow.Description,
        Status = workflow.Status,
        CreatedAt = workflow.CreatedAt
    };

    return Results.Ok(response);
});

app.MapPost("/workflows", async (CreateWorkflowRequest request, AppDbContext db) => {
    var validationContext = new ValidationContext(request);
    var validationResults = new List<ValidationResult>();

    var isValid = Validator.TryValidateObject(
        request,
        validationContext,
        validationResults,
        validateAllProperties: true
    );

    if (!isValid)
    {
        return Results.BadRequest(new
        {
            errors = validationResults.Select(result => result.ErrorMessage)
        });
    }
    
    var workflow = new Workflow
    {
        Id = Guid.NewGuid(),
        Name = request.Name,
        Description = request.Description,
        CreatedAt = DateTime.UtcNow
    };
    db.Workflows.Add(workflow);
    await db.SaveChangesAsync();

    var response = new WorkflowResponse
    {
        Id = workflow.Id,
        Name = workflow.Name,
        Description = workflow.Description,
        Status = workflow.Status,
        CreatedAt = workflow.CreatedAt
    };

    return Results.Created($"/workflows/{workflow.Id}", response);
});

app.MapPut("/workflows/{id}", async (Guid id, UpdateWorkflowRequest request, AppDbContext db) => {
    var workflow = await db.Workflows.FindAsync(id);
    if (workflow is null)
    {
        return Results.NotFound();
    }

    var validationContext = new ValidationContext(request);
    var validationResults = new List<ValidationResult>();

    var isValid = Validator.TryValidateObject(
        request,
        validationContext,
        validationResults,
        validateAllProperties: true
    );

    if (!isValid)
    {
        return Results.BadRequest(new
        {
            errors = validationResults.Select(result => result.ErrorMessage)
        });
    }

    workflow.Name = request.Name;
    workflow.Description = request.Description;
    workflow.Status = request.Status;
    
    await db.SaveChangesAsync();

    var response = new WorkflowResponse
    {
        Id = workflow.Id,
        Name = workflow.Name,
        Description = workflow.Description,
        Status = workflow.Status,
        CreatedAt = workflow.CreatedAt
    };

    return Results.Ok(response);
});

app.MapDelete("/workflows/{id}", async (Guid id, AppDbContext db) => {
    var workflow = await db.Workflows.FindAsync(id);
    if (workflow is null)
    {
        return Results.NotFound();
    }
    db.Workflows.Remove(workflow);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapPost("/workflows/{id}/execute", async (Guid id, ExecuteWorkflowRequest request, AppDbContext db, ExecutionQueue queue) => {
    var workflow = await db.Workflows.FindAsync(id);
    if (workflow is null)
    {
        return Results.NotFound();
    }

    var execution = new Execution
    {
        Id = Guid.NewGuid(),
        WorkflowId = workflow.Id,
        Status = ExecutionStatus.Pending,
        StartedAt = DateTime.UtcNow,
        Input = request.Input
    };

    db.Executions.Add(execution);
    await db.SaveChangesAsync();

    var message = new ExecutionMessage
    {
        ExecutionId = execution.Id
    };
    await queue.EnqueueAsync(message);

    var response = new ExecutionResponse
    {
        Id = execution.Id,
        WorkflowId = execution.WorkflowId,
        Status = execution.Status,
        StartedAt = execution.StartedAt,
        CompletedAt = execution.CompletedAt,
        ErrorMessage = execution.ErrorMessage
    };

    return Results.Created($"/executions/{execution.Id}", response);
});

app.MapGet("/executions/{id}", async (Guid id, AppDbContext db) => {
    var execution = await db.Executions
        .Where(e => e.Id == id)
        .Select(e => new ExecutionResponse
        {
            Id = e.Id,
            WorkflowId = e.WorkflowId,
            WorkflowName = e.Workflow.Name,
            Status = e.Status,
            StartedAt = e.StartedAt,
            CompletedAt = e.CompletedAt,
            ErrorMessage = e.ErrorMessage    
        })
        .FirstOrDefaultAsync();
    if (execution is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(execution);
});

app.MapGet("/executions/{id}/result", async (Guid id, AppDbContext db) => {
    var result = await db.JobResults
        .Where(r => r.Job.ExecutionId == id)
        .OrderByDescending(r => r.CreatedAt)
        .FirstOrDefaultAsync();

    if (result is null) {
        return Results.NotFound();
    }
    return Results.Ok(result);
});

app.MapPost("/executions/{id}/retry", async (Guid id, AppDbContext db, ExecutionQueue queue) => {
    var execution = await db.Executions.FirstOrDefaultAsync(e => e.Id == id);

    if (execution is null) {
        return Results.NotFound();
    }

    if (execution.Status != ExecutionStatus.Failed) {
        return Results.BadRequest("Only failed executions can be retried.");
    }

    var retryExecution = new Execution
    {
        Id = Guid.NewGuid(),
        WorkflowId = execution.WorkflowId,
        Input = execution.Input,
        Status = ExecutionStatus.Pending,
        StartedAt = DateTime.UtcNow
    };

    db.Executions.Add(retryExecution);

    await db.SaveChangesAsync();
    
    await queue.EnqueueAsync(new ExecutionMessage
    {
        ExecutionId = retryExecution.Id
    });

    var response = new ExecutionResponse
    {
        Id = retryExecution.Id,
        WorkflowId = retryExecution.WorkflowId,
        Status = retryExecution.Status,
        StartedAt = retryExecution.StartedAt,
        CompletedAt = retryExecution.CompletedAt,
        ErrorMessage = retryExecution.ErrorMessage
    };

    return Results.Created($"/executions/{retryExecution.Id}", response);
});

app.MapGet("/executions", async (AppDbContext db) => {
    var executions = await db.Executions
        .OrderByDescending(execution => execution.StartedAt)
        .Select(execution => new ExecutionResponse
        {
            Id = execution.Id,
            WorkflowId = execution.WorkflowId,
            WorkflowName = execution.Workflow.Name,
            Status = execution.Status,
            StartedAt = execution.StartedAt,
            CompletedAt = execution.CompletedAt,
            ErrorMessage = execution.ErrorMessage
        })
        .ToListAsync();

    return Results.Ok(executions);
});

app.Run();