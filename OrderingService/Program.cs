using Microsoft.EntityFrameworkCore;
using OrderingService.Data;

// Step 1 : Installed package
using Polly;
using Polly.Extensions;
using Polly.Extensions.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<OrderingDbContext>(opt => opt.UseSqlServer(@"Server=POOJA\SQLEXPRESS;Database=OrgEFDb_Microservice2;
            Trusted_Connection=True;Encrypt=False"));

// Step 2: Timeout policy
var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(
    TimeSpan.FromSeconds(20));
// If it takes more than 30 secs, it should fail

//Step 3: Retry policy
var retryPolicy = HttpPolicyExtensions.
    HandleTransientHttpError().
    WaitAndRetryAsync(
    retryCount: 2, // if fails, retry 2 more times
    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(3)
    // take break of 3 secs before making second attempt
    );

//Step 4: ResilencePolicy
var resilencPolicy = Policy.WrapAsync(
    timeoutPolicy, 
    retryPolicy); 


//builder.Services.AddHttpClient(); // Here we need to give base address wherever there is a specific call

//Centralized HttpClient configuration for Inventory Service
builder.Services.AddHttpClient(
    "InventoryService", Client =>
    {
        //Client.BaseAddress = new Uri("http://localhost:5086"); // Base address of Inventory Service
        Client.BaseAddress = new Uri("http://localhost:5001");
        // Client.Timeout = TimeSpan.FromSeconds(30); // Within 30 seconds the response should be received else return timeout
        Client.DefaultRequestHeaders.Add("Accept", "application/json");
    }
    ).AddPolicyHandler(resilencPolicy); // Step 5: Adding our resilence policy here while creating client

var app = builder.Build();
app.MapControllers();
app.Run();
