using Microsoft.EntityFrameworkCore;
using NotesAPI.Data;
using NotesAPI.DTOs;
using NotesAPI.Models;

namespace NotesAPI.Endpoints;

public static class NotesEndpoints
{
    public static void MapNotesEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/notes", async ([AsParameters] NotesQuery request, AppDbContext db) =>
        {
            var query = db.Notes
                .AsNoTracking()  //?
                .OrderByDescending(n => n.CreatedAt)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var normalizedSearch = request.Search.Trim();
                query = query.Where(n => n.Title.Contains(request.Search) || n.Content.Contains(request.Search));
            }

            var usePagination = request.Page.HasValue || request.PageSize.HasValue;
            if (!usePagination)
            {
                var allNotes = await query
                    .Select(n => new NoteDTO
                    {
                        Id = n.Id,
                        Title = n.Title,
                        Content = n.Content,
                        CreatedAt = n.CreatedAt
                    })
                    .ToListAsync();
                return Results.Ok(allNotes);
            }
        
            var page = request.Page.GetValueOrDefault(1);
            var pageSize = request.PageSize.GetValueOrDefault(20);
            var pagedResult = await query
                .ToPagedResultAsync(page, pageSize, n => new NoteDTO
                {
                    Id = n.Id,
                    Title = n.Title,
                    Content = n.Content,
                    CreatedAt = n.CreatedAt
                });
            return Results.Ok(pagedResult);
        });

        app.MapGet("/notes/{id:int}", async (int id, AppDbContext db) =>
        {
            var note = await db.Notes.FindAsync(id);
            return note != null ? Results.Ok(note) : Results.NotFound();
        }); 

        app.MapPost("/notes", async (CreateNoteRequest request, AppDbContext db) =>
        {
             var validationError = ValidateNote(request.Title, request.Content);
            if (validationError is not null)
                return Results.BadRequest(new { error = validationError });
            var note = new Note
            {
                Title = request.Title,
                Content = request.Content,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null
            };
            db.Notes.Add(note);
            await db.SaveChangesAsync();
            return Results.Created($"/notes/{note.Id}", note);
        });

        app.MapPut("/notes/{id:int}", async (int id, UpdateNoteRequest request, AppDbContext db) =>
        {
            var validationError = ValidateNote(request.Title, request.Content);
            if (validationError is not null)
                return Results.BadRequest(new { error = validationError });
            var note = await db.Notes.FindAsync(id);
            if (note == null) return Results.NotFound();

            note.Title = request.Title;
            note.Content = request.Content;
            note.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(note);
        }); 

        app.MapDelete("/notes/{id:int}", async (int id, AppDbContext db) =>
        {
            var note = await db.Notes.FindAsync(id);
            if (note == null) return Results.NotFound();

            db.Notes.Remove(note);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }); 
    }

    private static string? ValidateNote(string title, string content)
    {
        if (string.IsNullOrWhiteSpace(title))
            return "Title is required.";

        if (title.Length > 200)
            return "Title must be 200 characters or less.";

        if (string.IsNullOrWhiteSpace(content))
            return "Content is required.";

        return null;
    }
}