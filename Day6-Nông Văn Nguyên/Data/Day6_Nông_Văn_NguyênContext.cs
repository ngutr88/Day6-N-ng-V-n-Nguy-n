using Microsoft.EntityFrameworkCore;

public class Day6_Nông_Văn_NguyênContext(DbContextOptions<Day6_Nông_Văn_NguyênContext> options) : DbContext(options)
{
    public DbSet<Day6_Nông_Văn_Nguyên.Models.Product> Product { get; set; } = default!;
}
