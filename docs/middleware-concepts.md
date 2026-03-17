# Middleware i ASP.NET Core — Konsepter og Teori

> Research-dokument | DEV:API / RES Epic  
> Basert på kode fra tidligere prosjekt (TodoApi)

---

## Hva er Middleware?

I ASP.NET Core er middleware **byggesteiner i request-pipelinen**. Hver request går gjennom en rekke middleware-komponenter — som perler på en snor — før den når controlleren, og samme vei tilbake.

```
Request → [Logging] → [Auth] → [ExceptionHandler] → Controller
                                                         ↓
Response ← [Logging] ← [Auth] ← [ExceptionHandler] ← Controller
```

Hvert ledd kan:
- Gjøre noe **før** neste ledd (`next(context)`)
- Sende videre til neste ledd (`await next(context)`)
- Gjøre noe **etter** neste ledd er ferdig
- Kortslutte pipelinen (ikke kalle `next`) — f.eks. ved auth-feil

---

## 1. RequestLoggingMiddleware

### Hva gjør den?
Logger automatisk alle innkommende HTTP-requests — metode, path, statuskode og varighet — uten at du trenger å tenke på det i hver controller.

### Hvorfor IMiddleware (ikke inline)?
ASP.NET Core har to måter å lage middleware på:

```csharp
// Inline (konvensjonell) — ingen DI-støtte i constructor
app.Use(async (context, next) => { ... });

// IMiddleware — registreres i DI, støtter constructor injection
public class RequestLoggingMiddleware : IMiddleware { ... }
```

`IMiddleware` er å foretrekke når du trenger avhengigheter som `ILogger` — DI-containeren håndterer livssyklusen.

### Nøkkelkonsepter i koden

**TraceId og LogContext:**
```csharp
using (LogContext.PushProperty("TraceId", context.TraceIdentifier))
```
`TraceIdentifier` er en unik ID ASP.NET Core genererer for hver request. Ved å pushe den til `LogContext` (Serilog-konsept) vil alle log-meldinger innenfor den `using`-blokken automatisk få TraceId på seg — selv logger dypt nede i servicelaget. Nyttig for å spore en request gjennom hele systemet.

**try/catch/finally-mønsteret:**
```csharp
try   { await next(context); }           // Kjør resten av pipelinen
catch { exceptionOccurred = true; throw; } // Merk at exception skjedde, re-throw
finally { /* logg alltid */ }             // Kjører uansett — success eller exception
```
`finally` garanterer at logging skjer uansett utfall. Re-throw (`throw;`) er viktig — vi vil ikke svelge exceptions her, bare observere dem.

**MapLogLevel:**
```csharp
private static LogLevel MapLogLevel(int statusCode) => statusCode switch
{
    >= 500 => LogLevel.Error,
    >= 400 => LogLevel.Warning,
    _ => LogLevel.Information
};
```
`switch expression` med relational pattern matching (C# 9+). Leser som: "hvis >= 500, da Error; hvis >= 400, da Warning; ellers Information." Elegant og lettlest.

### Registrering i Program.cs
```csharp
// Registrer som transient (IMiddleware krever dette)
builder.Services.AddTransient<RequestLoggingMiddleware>();

// Legg til i pipeline — rekkefølge er viktig!
app.UseMiddleware<RequestLoggingMiddleware>();
```

---

## 2. GlobalExceptionHandler

### Hva gjør den?
Fanger opp **uventede exceptions** som ikke er håndtert andre steder — kobling til database feiler, null references, osv. — og returnerer et strukturert feilsvar i stedet for en stack trace.

### IExceptionHandler vs. custom middleware
ASP.NET Core 8 introduserte `IExceptionHandler` som et dedikert grensesnitt for unntakshåndtering:

```csharp
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
```

`TryHandleAsync` returnerer `bool` — `true` betyr "jeg håndterte denne, stopp her". Dette gjør det mulig å ha flere exception handlers i kjede for forskjellige exception-typer.

**Primary Constructor (C# 12):**
```csharp
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
```
Syntaktisk sukker — parametrene blir automatisk felt du kan bruke i klassen, uten å skrive constructor-body manuelt.

### ProblemDetails — RFC 7807
```csharp
var problem = new ProblemDetailsWithTrace
{
    Title = title,
    Detail = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development"
        ? exception.Message
        : "An unexpected error occurred...",
    Status = (int)statusCode,
    Instance = httpContext.Request.Path,
    TraceId = traceId
};
```
`ProblemDetails` er en standardisert måte (RFC 7807) å returnere feilsvar fra HTTP APIer. Gir konsistent format som klienter kan parse. 

Legg merke til environment-sjekken: i Development vises faktisk feilmelding, i Production en generisk melding. Aldri eksponer stack traces i produksjon.

### MapException
```csharp
private static (HttpStatusCode statusCode, string title) MapException(Exception ex)
{
    return ex switch
    {
        DbUpdateException => (HttpStatusCode.InternalServerError, "Database error"),
        _ => (HttpStatusCode.InternalServerError, "An error occurred...")
    };
}
```
`switch expression` med type pattern matching — `DbUpdateException =>` matcher hvis exception er av den typen. `_` er wildcard/default. Returnerer en tuple `(statusCode, title)`.

### Result-pattern vs. GlobalExceptionHandler — forskjellen

| | Result-pattern | GlobalExceptionHandler |
|---|---|---|
| **Brukes for** | Forventede forretningsfeil | Uventede systemfeil |
| **Eksempler** | IndexNotFound, NoMatchingResults, ValidationFailed | DB-kobling feiler, NullReference, timeout |
| **Flyt** | Returneres eksplisitt fra service | Kastes som exception, fanges automatisk |
| **Statuskode** | 404, 400, 422 osv. | 500 (oftest) |

### Registrering i Program.cs
```csharp
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// I pipeline:
app.UseExceptionHandler();
```

---

## 3. BasicAuthHandler

### Hva gjør den?
Implementerer HTTP Basic Authentication — validerer `Authorization: Basic <base64>` header og oppretter en `ClaimsPrincipal` (den autentiserte brukeren) som resten av systemet kan bruke.

### AuthenticationHandler<T>
```csharp
public class BasicAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IUserService userService) : AuthenticationHandler<AuthenticationSchemeOptions>
```
`AuthenticationHandler<T>` er ASP.NET Cores base class for auth-handlers. Den håndterer mye boilerplate — du implementerer bare `HandleAuthenticateAsync()` og returnerer `AuthenticateResult`.

### Base64-dekoding av credentials
```csharp
var base64Part = authHeader["Basic ".Length..];          // Range operator — hopp over "Basic "
var credentialBytes = Convert.FromBase64String(base64Part);
var credentials = Encoding.UTF8.GetString(credentialBytes).Split([':'], 2);
```
`authHeader["Basic ".Length..]` — range operator (C# 8+), tilsvarer `Substring("Basic ".Length)`. `.Split([':'], 2)` splitter på første kolon maks, slik at passord som inneholder `:` ikke ødelegger parsingen.

### Claims og Principal
```csharp
var claims = new[]
{
    new Claim(ClaimTypes.Name, username),
    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
};
var identity = new ClaimsIdentity(claims, Scheme.Name);
var principal = new ClaimsPrincipal(identity);
var ticket = new AuthenticationTicket(principal, Scheme.Name);
```

Hierarkiet:
```
AuthenticationTicket
  └── ClaimsPrincipal   (brukeren)
        └── ClaimsIdentity  (én identitet, kan ha flere)
              └── Claim[]   (navn, ID, roller, osv.)
```

Claims er nøkkel/verdi-par som beskriver brukeren. `[Authorize]` i controllers bruker disse.

### Result-pattern i auth
```csharp
Result<User> result = await userService.AuthenticateUserAsync(username, password);

if (!result.IsSuccess)
    return AuthenticateResult.Fail(result.Error!.Description);

if (result.Value is not { } user)
    return AuthenticateResult.Fail("Unexpected null value");
```
`result.Value is not { } user` — null-check med pattern matching. `{ }` matcher alle non-null verdier og binder til `user`. Dersom `IsSuccess` er `true` skal ikke Value være null, men dette er en defensiv sjekk.

`!`-operatoren (`result.Error!`) er null-forgiving — vi vet at `Error` ikke er null når `IsSuccess` er false (kontrakten i Result-implementasjonen), men kompilatoren vet det ikke.

### Registrering i Program.cs
```csharp
builder.Services.AddAuthentication("BasicAuth")
    .AddScheme<AuthenticationSchemeOptions, BasicAuthHandler>("BasicAuth", null);

// I pipeline:
app.UseAuthentication();
app.UseAuthorization();
```

---

## Rekkefølge i pipelinen — viktig!

Middleware kjøres i den rekkefølgen det registreres. Typisk rekkefølge:

```csharp
app.UseExceptionHandler();          // Ytterst — fanger alt
app.UseMiddleware<RequestLoggingMiddleware>(); // Logger alt
app.UseAuthentication();            // Hvem er du?
app.UseAuthorization();             // Har du tilgang?
app.MapControllers();               // Til slutt — controllers
```

**Hvorfor rekkefølge er kritisk:** `UseAuthentication()` må komme før `UseAuthorization()`. `UseExceptionHandler()` bør komme ytterst så den fanger exceptions fra alle påfølgende ledd.

---

## 4. LoggingExtensions

### Hva gjør den?
En extension-klasse som setter opp Serilog som logging-implementasjon for hele applikasjonen, og henter loggkonfigurasjon fra `appsettings.json` — slik at du slipper å hardkode logging-innstillinger i koden.

### Hvorfor extension method?
```csharp
public static WebApplicationBuilder AddSerilog(this WebApplicationBuilder builder)
```
Ved å lage dette som en extension method på `WebApplicationBuilder` kan `Program.cs` holdes ryddig og lesbar gjennom method chaining:

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder
    .AddSerilog()
    .NesteMettode()
    ...
```

Alternativet — å skrive all Serilog-konfigurasjonen direkte i `Program.cs` — fungerer, men gjør filen rotete og vanskeligere å lese.

### Serilog vs. innebygd ASP.NET Core logging
ASP.NET Core kommer med innebygd logging (`Microsoft.Extensions.Logging`) som funker rett ut av boksen. Serilog er en tredjeparts logger som bygger oppå det samme `ILogger<T>`-grensesnittet, men gir deg mer:
- Strukturert logging (søkbare nøkkel/verdi-par, ikke bare tekststrenger)
- Sinks — send logger til fil, database, Seq, osv.
- Enrichers — legg til kontekst automatisk (maskin, miljø, TraceId)
- Finkornet nivåkontroll per namespace

Ved å kalle `builder.Host.UseSerilog()` bytter du ut den innebygde implementasjonen med Serilog under panseret — men all kode som bruker `ILogger<T>` trenger ikke endres.

### ReadFrom.Configuration()
```csharp
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
```
`ReadFrom.Configuration()` leser Serilog-innstillingene fra `appsettings.json` i stedet for å hardkode dem. Det betyr at du kan justere log-levels, sinks og filtre per miljø (Development/Production) uten å endre koden:

```json
// appsettings.Development.json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    }
  }
}
```

### Oppdatert oppsummering-tabell

---

## Oppsummering

| Komponent | Grensesnitt | Hensikt |
|---|---|---|
| `RequestLoggingMiddleware` | `IMiddleware` | Logger alle requests automatisk |
| `GlobalExceptionHandler` | `IExceptionHandler` | Fanger uventede exceptions, returnerer ProblemDetails |
| `BasicAuthHandler` | `AuthenticationHandler<T>` | Validerer Basic Auth-header, oppretter ClaimsPrincipal |
| `LoggingExtensions` | Extension method | Bytter ut innebygd logging med Serilog, leser config fra appsettings |
