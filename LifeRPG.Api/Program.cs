using LifeRPG.Api.Data;
using LifeRPG.Api.Models;
using LifeRPG.Api.Contracts.Characters;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using LifeRPG.Api.Contracts.Auth;
using LifeRPG.Api.Contracts.Quests;

var builder = WebApplication.CreateBuilder(args);

// --------------------
// DATABASE
// --------------------

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// --------------------
// IDENTITY
// --------------------

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        // правила пароля для MVP
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status401Unauthorized;

        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode =
            StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    };
});

// --------------------
// CORS
// --------------------

builder.Services.AddCors(options =>
{
    options.AddPolicy("React", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseCors("React");

app.UseAuthentication();
app.UseAuthorization();


app.MapPost(
    "/api/auth/register",
    async (
        RegisterRequest request,
        UserManager<ApplicationUser> userManager
    ) =>
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.BadRequest(
                new { message = "Все поля обязательны." }
            );
        }

        var user = new ApplicationUser
        {
            UserName = request.Username.Trim(),
            Email = request.Email.Trim()
        };

        var result = await userManager.CreateAsync(
            user,
            request.Password
        );

        if (!result.Succeeded)
        {
            return Results.BadRequest(new
            {
                errors = result.Errors.Select(e => e.Description)
            });
        }

        return Results.Ok(new
        {
            message = "Пользователь зарегистрирован.",
            user.Id,
            user.UserName,
            user.Email
        });
    }
);


app.MapPost(
    "/api/auth/login",
    async (
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager
    ) =>
    {
        ApplicationUser? user;

        if (request.Login.Contains('@'))
            user = await userManager.FindByEmailAsync(request.Login);
        else
            user = await userManager.FindByNameAsync(request.Login);

        if (user is null)
            return Results.Unauthorized();

        var result =
            await signInManager.PasswordSignInAsync(
                user,
                request.Password,
                request.RememberMe,
                lockoutOnFailure: true
            );

        if (!result.Succeeded)
            return Results.Unauthorized();

        return Results.Ok(new
        {
            user.Id,
            user.UserName,
            user.Email
        });
    }
);


app.MapGet(
    "/api/auth/me",
    async (
        HttpContext context,
        UserManager<ApplicationUser> userManager
    ) =>
    {
        var user =
            await userManager.GetUserAsync(context.User);

        if (user is null)
            return Results.Unauthorized();

        return Results.Ok(new
        {
            user.Id,
            user.UserName,
            user.Email,
            user.CreatedAt
        });
    }
)
.RequireAuthorization();

app.MapPost(
    "/api/auth/logout",
    async (
        SignInManager<ApplicationUser> signInManager
    ) =>
    {
        await signInManager.SignOutAsync();

        return Results.NoContent();
    }
)
.RequireAuthorization();


app.MapPost("/api/characters", async (
    CreateCharacterRequest request,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var name = request.Name?.Trim();

    if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        return Results.BadRequest(new
        {
            message = "Имя должно содержать от 1 до 100 символов."
        });

    var exists = await db.Characters
        .AnyAsync(c => c.UserId == user.Id);

    if (exists)
        return Results.Conflict(new
        {
            message = "Персонаж уже существует."
        });

    var character = new Character
    {
        UserId = user.Id,
        Name = name
    };

    db.Characters.Add(character);
    await db.SaveChangesAsync();

    return Results.Created("/api/characters/me", new
    {
        character.Id,
        character.Name,
        character.Level,
        character.TotalXp,
        character.CreatedAt
    });
})
.RequireAuthorization();


app.MapGet("/api/characters/me", async (
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var character = await db.Characters
        .AsNoTracking()
        .Where(c => c.UserId == user.Id)
        .Select(c => new
        {
            c.Id,
            c.Name,
            c.Level,
            c.TotalXp,
            c.CreatedAt
        })
        .FirstOrDefaultAsync();

    if (character is null)
        return Results.NotFound(new
        {
            message = "Персонаж не найден."
        });

    return Results.Ok(character);
})
.RequireAuthorization();


app.MapPost("/api/quests", async (
    CreateQuestRequest request,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var character = await db.Characters
        .FirstOrDefaultAsync(c => c.UserId == user.Id);

    if (character is null)
        return Results.NotFound(new
        {
            message = "Сначала создайте персонажа."
        });

    var title = request.Title?.Trim();
    var description = request.Description?.Trim();

    if (string.IsNullOrWhiteSpace(title) || title.Length > 150)
        return Results.BadRequest(new
        {
            message = "Название должно содержать от 1 до 150 символов."
        });

    if (description?.Length > 4000)
        return Results.BadRequest(new
        {
            message = "Описание слишком длинное."
        });

    var quest = new Quest
    {
        CharacterId = character.Id,
        Title = title,
        Description = string.IsNullOrEmpty(description)
            ? null
            : description,
        Deadline = request.Deadline
    };

    db.Quests.Add(quest);
    await db.SaveChangesAsync();

    return Results.Created($"/api/quests/{quest.Id}", new
    {
        quest.Id,
        quest.Title,
        quest.Description,
        quest.Status,
        quest.AcceptedAt,
        quest.Deadline
    });
})
.RequireAuthorization();


app.MapGet("/api/quests", async (
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var quests = await db.Quests
        .AsNoTracking()
        .Where(q => q.Character.UserId == user.Id)
        .OrderByDescending(q => q.AcceptedAt)
        .Select(q => new
        {
            q.Id,
            q.Title,
            q.Description,
            q.Status,
            q.AcceptedAt,
            q.Deadline,
            q.CompletedAt
        })
        .ToListAsync();

    return Results.Ok(quests);
})
.RequireAuthorization();


app.MapGet("/api/quests/{id:int}", async (
    int id,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var quest = await db.Quests
        .AsNoTracking()
        .Where(q => q.Id == id &&
                    q.Character.UserId == user.Id)
        .Select(q => new
        {
            q.Id,
            q.Title,
            q.Description,
            q.Status,
            q.AcceptedAt,
            q.Deadline,
            q.CompletedAt
        })
        .FirstOrDefaultAsync();

    if (quest is null)
        return Results.NotFound();

    return Results.Ok(quest);
})
.RequireAuthorization();


app.MapPost("/api/quests/{id:int}/complete", async (
    int id,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var quest = await db.Quests
        .FirstOrDefaultAsync(q =>
            q.Id == id &&
            q.Character.UserId == user.Id);

    if (quest is null)
        return Results.NotFound();

    if (quest.Status != "Active")
        return Results.Conflict(new
        {
            message = "Квест уже завершён."
        });

    quest.Status = "Completed";
    quest.CompletedAt = DateTime.UtcNow;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        quest.Id,
        quest.Title,
        quest.Status,
        quest.CompletedAt
    });
})
.RequireAuthorization();


app.MapGet("/api/quests/{questId:int}/logs", async (
    int questId,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var exists = await db.Quests.AnyAsync(q =>
        q.Id == questId &&
        q.Character.UserId == user.Id);

    if (!exists)
        return Results.NotFound();

    var entries = await db.QuestLogEntries
        .AsNoTracking()
        .Where(e => e.QuestId == questId &&
                    e.Quest.Character.UserId == user.Id)
        .OrderBy(e => e.CreatedAt)
        .ThenBy(e => e.Id)
        .Select(e => new
        {
            e.Id,
            e.Content,
            e.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(entries);
})
.RequireAuthorization();


app.MapPost("/api/quests/{questId:int}/logs", async (
    int questId,
    CreateQuestLogRequest request,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var exists = await db.Quests.AnyAsync(q =>
        q.Id == questId &&
        q.Character.UserId == user.Id);

    if (!exists)
        return Results.NotFound();

    var content = request.Content?.Trim();

    if (string.IsNullOrWhiteSpace(content) ||
        content.Length > 4000)
        return Results.BadRequest(new
        {
            message = "Запись должна содержать от 1 до 4000 символов."
        });

    var entry = new QuestLogEntry
    {
        QuestId = questId,
        Content = content
    };

    db.QuestLogEntries.Add(entry);
    await db.SaveChangesAsync();

    return Results.Created(
        $"/api/quests/{questId}/logs/{entry.Id}",
        new
        {
            entry.Id,
            entry.Content,
            entry.CreatedAt
        });
})
.RequireAuthorization();


app.MapDelete("/api/quests/{questId:int}/logs/{id:int}", async (
    int questId,
    int id,
    HttpContext context,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) =>
{
    var user = await userManager.GetUserAsync(context.User);

    if (user is null)
        return Results.Unauthorized();

    var entry = await db.QuestLogEntries
        .FirstOrDefaultAsync(e =>
            e.Id == id &&
            e.QuestId == questId &&
            e.Quest.Character.UserId == user.Id);

    if (entry is null)
        return Results.NotFound();

    db.QuestLogEntries.Remove(entry);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.RequireAuthorization();


app.Run();