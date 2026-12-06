using Microsoft.EntityFrameworkCore;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The application's one database context. It has no entities yet; the platform package adds
/// the conventions and the schema package the entities (05-architecture.md §3.8).
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
