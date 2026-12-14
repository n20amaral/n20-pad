using Microsoft.EntityFrameworkCore;

namespace Pad.Web.Data;

public sealed class PadDbContext(DbContextOptions<PadDbContext> options) : DbContext(options);
